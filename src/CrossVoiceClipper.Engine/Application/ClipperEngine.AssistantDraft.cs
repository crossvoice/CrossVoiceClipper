using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Categories;
using CrossVoiceClipper.Engine.Infrastructure.Guide;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>M6.1 (D255; Technical Architecture §38): a template from a pasted list. The list is read inside the question that brings it; the texts of each category that no suggestion of
/// Clipper's covers are written afterwards, one by one, while I review the rest or talk about something else. The draft is kept in the application's settings, outside the templates and
/// the conversations, until «Crear plantilla» or «Descartar». The extraction waits paused meanwhile, as with a request to the Compositor.</summary>
public sealed partial class ClipperEngine
{
    const string TemplateDraftKey = "template_draft";
    /// <summary>How many times an answer is asked for: once, and twice more with what is wrong with it.</summary>
    const int DraftAttempts = 3;
    /// <summary>Categories in a row the model fails on before the writing stops: it is no longer about one of them.</summary>
    const int DraftFailures = 3;

    /// <summary>The draft there is, or null. With what follows, guarded by <see cref="_assistantSync"/>.</summary>
    TemplateDraft? _draft;
    DraftWork? _draftWork;
    /// <summary>Why the last writing stopped by itself, as a question's failure says it.</summary>
    string? _draftError;
    Task _draftWriting = Task.CompletedTask;

    /// <summary>The writing going on: the categories asked for, in order.</summary>
    sealed class DraftWork(CancellationTokenSource stop)
    {
        public readonly CancellationTokenSource Stop = stop;
        public readonly List<string> Left = [];
        public int Done;
    }

    static readonly JsonSerializerOptions DraftJson = new(JsonSerializerDefaults.Web);

    void ReadDraft()
    {
        if (_app.Get(TemplateDraftKey) is not { Length: > 0 } stored) return;
        try
        {
            // What was being written when Clipper closed is still to be written; what was only being written again keeps its texts.
            if (JsonSerializer.Deserialize<TemplateDraft>(stored, DraftJson) is { } draft) _draft = draft with { Categories = [.. draft.Categories.Select(Rested)] };
        }
        catch (JsonException ex) { SafeLog(DiagnosticLevels.Warning, ErrorCodes.Unexpected, null, "the template's draft cannot be read: " + ex.Message); }
    }

    /// <summary>The draft as it is stored, for a measurement or a test; null when there is none.</summary>
    internal string? DraftForTests() => _app.Get(TemplateDraftKey);

    static DraftCategory Rested(DraftCategory category) => category.State is DraftState.Ready or DraftState.Failed ? category
        : category with { State = category.Written ? DraftState.Ready : DraftState.Waiting, Again = false };

    // Called inside _assistantSync.
    void KeepDraft(TemplateDraft? draft)
    {
        _draft = draft;
        if (draft is null) _app.Delete(TemplateDraftKey);
        else _app.Set((TemplateDraftKey, JsonSerializer.Serialize(draft, DraftJson)));
    }

    // Called inside _assistantSync.
    TemplateDraft RequireDraft(Guid id) => _draft is { } draft && draft.Id == id ? draft : throw new ClipperException(ErrorCodes.AssistantGone, "the draft is not there any more");

    static AssistantPiece DraftPiece(TemplateDraft draft) => new(null, Draft: draft.Id);

    /// <summary>Whether a question's answer shows the draft there is. Called inside _assistantSync.</summary>
    bool Shows(AssistantAsked turn) => _draft is { } draft && turn.Blocks.Any(b => b.Draft == draft.Id);

    /// <summary>A draft that was waiting is the first thing of an empty conversation (209 A): after closing Clipper, or after «+». Called inside _assistantSync.</summary>
    AssistantTalk? WithDraft(Guid id, AssistantTalk? talk)
    {
        if (_draft is not { } draft || talk is { Turns.Count: > 0 }) return talk;
        talk ??= TalkOf(id);
        talk.Turns.Add(new AssistantAsked(null, null, "", null, draft.Language, _time.GetUtcNow())
        {
            State = AssistantTurnState.Done, Blocks = [Say(Tx("Assistant.Draft.Kept")), DraftPiece(draft)],
        });
        return talk;
    }

    /// <summary>Whether the active model also says which suggestion covers a category, and changes the draft from what I write. The 4B takes one suggestion in three for something else and misses one change in
    /// four (reports/M6.1-MEASUREMENT-20261221.md), so with it only the suggestions named as such are used, and the draft is changed in its rows.</summary>
    bool AssistantWritesFreely() => AssistantConverses();

    // ------------------------------------------------------------------ the draft as it is shown

    // Called inside _assistantSync.
    AssistantDraftDto DraftDto(TemplateDraft draft)
    {
        var left = draft.Categories.Count(c => c.On && !c.Written && c.State != DraftState.Writing);
        var notes = new List<AssistantTextDto>();
        if (draft.Cut > 0) notes.Add(Tx("Assistant.Draft.Note.More", ("max", NumberOf(draft.Cut))));
        bool held;
        lock (_draftHeld) held = _draftHeld.Count > 0;
        if (_draftWork is not null && held) notes.Add(Tx("Assistant.Draft.Note.Extraction"));
        // The 4B writes English that classifies as well and poor Spanish (reports/M6.1-MEASUREMENT-20261221.md).
        if (ActiveLlmId() == PreviousRecommendedLlm && (left > 0 || draft.Categories.Any(c => c.From == DraftFrom.Model)))
            notes.Add(Tx("Assistant.Draft.Note.Model", ("model", TextOf(ActiveModelOrNull() ?? "")), ("better", TextOf(_catalog.RecommendedLlm.Name))));
        return new AssistantDraftDto(draft.Id, draft.Name, draft.Language, _draftWork is not null, _draftWork?.Done ?? 0, _draftWork is { } work ? work.Done + work.Left.Count + (draft.Categories.Any(c => c.State == DraftState.Writing) ? 1 : 0) : 0, left, draft.Chosen.Count,
            [.. draft.Categories.Select(c => DraftCategoryDto(draft, c))], notes, _draftWork is null ? _draftError : null,
            draft.Pages?.Select(p => new AssistantDraftPageDto(p.Title, p.Address, p.Wiki, p.Licence, p.LicenceAddress)).ToList());
    }

    static AssistantDraftCategoryDto DraftCategoryDto(TemplateDraft draft, DraftCategory category)
    {
        var looks = new List<AssistantTextDto>();
        if (category.State == DraftState.Failed) looks.Add(Tx("Assistant.Draft.Look.Failed"));
        if (category.On && category.Listed is { } listed) looks.Add(Tx("Assistant.Draft.Look.Renamed", ("listed", TextOf(listed))));
        if (category.On && DraftRules.LacksSound(category)) looks.Add(Tx("Assistant.Draft.Look.NoSound"));
        if (DraftRules.NearlyThe(draft, category) is { } near) looks.Add(Tx("Assistant.Draft.Look.Near", ("name", CodeOf(near.Name))));
        return new AssistantDraftCategoryDto(category.Id, category.Name, category.Category.Kind, category.Category.SoundGroups, TemplateContent.TextFor(category.Category, draft.Language), category.On,
            category.State switch { DraftState.Writing => AssistantDraftState.Writing, DraftState.Failed => AssistantDraftState.Failed, DraftState.Waiting => AssistantDraftState.Waiting, _ => AssistantDraftState.Ready },
            category.From switch
            {
                DraftFrom.Suggestion when CategorySuggestions.All.Suggestions.FirstOrDefault(s => s.Id == category.By) is { } s => Tx("Assistant.Draft.From.Suggestion", ("name", TextOf(s.Label.GetValueOrDefault(draft.Language) ?? s.Label[Languages.English]))),
                DraftFrom.Model => Tx("Assistant.Draft.From.Model", ("model", TextOf(category.By ?? ""))),
                DraftFrom.Own => Tx("Assistant.Draft.From.Own"),
                _ => null,
            }, looks);
    }

    /// <summary>The draft as the assistant's conversation is told of it, or null when there is none.</summary>
    string? ToldDraft()
    {
        lock (_assistantSync)
            return _draft is { } draft ? $"A draft of a template, {Quoted(draft.Name)}, waits in this panel for them to review it: {draft.Categories.Count} categories, {draft.Categories.Count(c => c.On)} marked. "
                + "It is not a template, and no project can use it, until they press its button that creates it" : null;
    }

    // ------------------------------------------------------------------ the list

    /// <summary>The question brought a list: its categories, the suggestion that covers each one, and a draft with them. Under the question's own turn of the model.</summary>
    /// <summary>M9.5: whether what was read as a list of categories is one category, asked for in a line with a project open that has a template.</summary>
    async Task<bool> OnlyOneAsync(AssistantAsked turn, AssistantFacts facts, CancellationToken token)
    {
        if (facts.ProjectId is null || facts.TemplateId is null || turn.Pasted is not null || turn.Question.Trim().Contains('\n')) return false;
        try { return (await AskListAsync(TemplateWriter.ListForm("", turn.Question, _assistant.Context), token).ConfigureAwait(false)).List is { Count: 1 }; }
        catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantFailed) { return false; }
    }

    async Task ListAsync(AssistantAsked turn, CancellationToken token)
    {
        turn.Listing = true;
        var (message, source) = turn.Pasted is { } pasted ? (turn.Question, pasted) : ("", turn.Question);
        var (blocks, told) = await DraftFromAsync(turn, message, source, null, token).ConfigureAwait(false);
        Finish(turn, blocks, told);
    }

    /// <summary>A draft from a text: what the answer shows, and how the conversation is told of it. Under a turn of the model that the caller holds.</summary>
    async Task<(List<AssistantPiece> Blocks, string Told)> DraftFromAsync(AssistantAsked turn, string message, string source, IReadOnlyList<DraftPage>? pages, CancellationToken token)
    {
        lock (_assistantSync)
            if (_draft is { } there)
                return ShowTheOne(there);
        HoldForDraft();
        try
        {
            var items = new List<ListedCategory>();
            var more = false;
            foreach (var part in TemplateWriter.Parts(source, _assistant.Context))
            {
                var (listed, whole) = await AskListAsync(TemplateWriter.ListForm(message, part, _assistant.Context), token).ConfigureAwait(false);
                items.AddRange(listed);
                more |= !whole;
            }
            // The same name twice is the same category, whatever its signs and accents.
            items = [.. items.DistinctBy(i => AssistantLanguage.Key(i.Name) is { Length: > 0 } key ? key : i.Name)];
            return await DraftOfAsync(turn, items, more, source, pages, null, token).ConfigureAwait(false);
        }
        finally { ReleaseForDraft(); }
    }

    /// <summary>A draft of these categories (M6.1's list, or what the model read on wiki pages, M6.2): the suggestion that covers each one, a name, and the draft, whose texts are
    /// written afterwards. <paramref name="source"/> is what the examples are checked against; <paramref name="named"/>, a name already given. Under a turn of the model that the caller
    /// holds, with the extraction held.</summary>
    async Task<(List<AssistantPiece> Blocks, string Told)> DraftOfAsync(AssistantAsked turn, List<ListedCategory> items, bool more, string source, IReadOnlyList<DraftPage>? pages, string? named,
        CancellationToken token)
    {
        lock (_assistantSync)
            if (_draft is { } there)
                return ShowTheOne(there);
        if (items.Count > DraftRules.MaxCategories) (items, more) = (items[..DraftRules.MaxCategories], true);
        if (items.Count == 0) return ([Say(Tx("Assistant.Draft.None"))], "found no categories in the text for a template");
        var suggestions = CategorySuggestions.All.Suggestions;
        var (name, matches) = ("", TemplateWriter.Named(source, items, SuggestionNamed));
        try
        {
            var answer = await _assistant.FillAsync(TemplateWriter.MatchForm(turn.Question, turn.Language, items, suggestions), token).ConfigureAwait(false);
            var read = TemplateWriter.ReadMatch(answer.Content, items, suggestions, matches);
            name = read.Name;
            if (AssistantWritesFreely()) matches = read.Matches;
        }
        catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantFailed)
        {
            // Without it more categories are written, which only takes longer.
            SafeLog(DiagnosticLevels.Warning, ex.Code, ex.Args, ex.Detail);
        }
        IReadOnlyCollection<string> templates;
        lock (_sync) templates = [.. _app.ListTemplates().Select(t => t.Name)];
        if (named is { Length: > 0 }) name = named;
        if (name.Length == 0) name = ScreenNames.Current.Text(turn.Shown, "Assistant.Draft.Name");
        var draft = new TemplateDraft(Guid.NewGuid(), DraftRules.Unique(name, templates, CategoryNames.TemplateMaxLength), turn.Language, source, _time.GetUtcNow(), Listed(items, matches), more ? items.Count : 0,
            pages is { Count: > 0 } ? pages : null);
        lock (_assistantSync)
        {
            // «Deshacer» of one created or discarded brought it back while this list was read: it has what I corrected in it.
            if (_draft is { } back) return ShowTheOne(back);
            KeepDraft(draft);
            _draftError = null;
        }
        // It waits for this question's turn of the model to end, and the answer already shows it as being written.
        WriteCategories([.. draft.ToWrite.Select(c => c.Id)]);
        var covered = matches.Count(m => m is not null);
        return ([Say(covered == 0 ? Tn("Assistant.Draft.Found.New", items.Count) : covered == items.Count ? Tn("Assistant.Draft.Found.Known", items.Count)
            : Tn("Assistant.Draft.Found", items.Count - covered, ("categories", NumberOf(items.Count)), ("known", NumberOf(covered)))), DraftPiece(draft)],
            $"wrote the draft of a template, {Quoted(draft.Name)}, with {items.Count} categories, for them to review in the panel");
    }

    /// <summary>A list with a draft already there: there is one at a time.</summary>
    static (List<AssistantPiece> Blocks, string Told) ShowTheOne(TemplateDraft there) =>
        ([Say(Tx("Assistant.Draft.Already", ("name", TextOf(there.Name)))), DraftPiece(there)], "said there is already a draft of a template, and showed it");

    /// <summary>The categories of a text, and whether the answer got to its end.</summary>
    async Task<(IReadOnlyList<ListedCategory> List, bool Whole)> AskListAsync(AssistantForm form, CancellationToken token)
    {
        for (var attempt = 1; ; attempt++)
        {
            var answer = await _assistant.FillAsync(form, token).ConfigureAwait(false);
            if (TemplateWriter.ReadList(answer.Content) is { } list) return (list, answer.Whole);
            if (attempt == DraftAttempts) throw new ClipperException(ErrorCodes.AssistantFailed, "unreadable list", ClipperException.Arg("reason", "unreadable"));
        }
    }

    /// <summary>The categories of a list as a draft has them: names valid and unique, each with its suggestion's own texts or still to be written.</summary>
    static IReadOnlyList<DraftCategory> Listed(IReadOnlyList<ListedCategory> items, IReadOnlyList<CategorySuggestionDto?> matches)
    {
        var list = new List<DraftCategory>();
        foreach (var (item, match) in items.Zip(matches)) list.Add(NewCategory(item, match, [.. list.Select(c => c.Name)]));
        return list;
    }

    static DraftCategory NewCategory(ListedCategory item, CategorySuggestionDto? suggestion, IReadOnlyCollection<string> taken)
    {
        var clean = DraftRules.Clean(item.Name);
        // A name of nothing but signs: what it is says it better than they do.
        if (clean.Length == 0) clean = DraftRules.Clean(item.About) is { Length: > 0 } about ? about : "1";
        var name = DraftRules.Unique(clean, taken);
        var category = new CategoryDto(Guid.NewGuid().ToString("N"), name, null, item.Kind, item.SoundGroups, new Dictionary<string, CategoryTextDto>());
        // Only a name that was shortened or numbered is worth a look, not one that lost a sign.
        var draft = new DraftCategory(category, item.About, DraftState.Waiting, Listed: AssistantLanguage.Key(name) == AssistantLanguage.Key(item.Name) ? null : item.Name.Trim());
        return suggestion is null ? draft : draft with
        {
            Category = category with { Kind = suggestion.Kind, SoundGroups = suggestion.SoundGroups, Texts = suggestion.Texts }, State = DraftState.Ready, From = DraftFrom.Suggestion, By = suggestion.Id,
        };
    }

    // ------------------------------------------------------------------ the texts, one category after another

    /// <summary>Asks for these categories to be written: the writing going on takes them, <paramref name="first"/> before what it had left, or one starts.</summary>
    void WriteCategories(IReadOnlyList<string> ids, bool first = false)
    {
        lock (_assistantSync)
        {
            if (ids.Count == 0 || _draft is null || _assistantStop.IsCancellationRequested) return;
            if (_draftWork is { } going && !going.Stop.IsCancellationRequested)
            {
                IReadOnlyList<string> added = [.. ids.Where(id => !going.Left.Contains(id))];
                if (first) going.Left.InsertRange(0, added); else going.Left.AddRange(added);
                return;
            }
            _draftError = null;
            var work = _draftWork = new DraftWork(CancellationTokenSource.CreateLinkedTokenSource(_assistantStop.Token));
            work.Left.AddRange(ids);
            // Held from here, before the list that brought it lets the extraction go.
            lock (_draftHeld) _draftHolds++;
            // One that is stopping ends first: its last request still has the model.
            var before = _draftWriting;
            _draftWriting = Task.Run(async () =>
            {
                PauseForDraft();
                await before.ConfigureAwait(false);
                await WriteDraftAsync(work).ConfigureAwait(false);
            });
        }
        RaiseAssistant(null);
    }

    async Task WriteDraftAsync(DraftWork work)
    {
        var watch = Stopwatch.StartNew();
        var token = work.Stop.Token;
        var (written, failed, inARow) = (0, 0, 0);
        Interlocked.Increment(ref _questions);
        try
        {
            // Writing it again after a load that failed tries it again, as a question does.
            _llmFailure = null;
            await AsQuestionAsync(async () =>
            {
                while (NextToWrite(work) is { } next)
                {
                    token.ThrowIfCancellationRequested();
                    RaiseAssistant(null);
                    var model = ActiveLlmId();
                    try
                    {
                        await WriteCategoryAsync(next.Draft, next.Category, token).ConfigureAwait(false);
                        (written, inARow) = (written + 1, 0);
                    }
                    catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantFailed)
                    {
                        SafeLog(DiagnosticLevels.Warning, ex.Code, ex.Args, ex.Detail);
                        if (ActiveLlmId() != model)
                        {
                            // Another model was chosen in Modelos meanwhile: that one writes it.
                            lock (_assistantSync)
                                if (_draft?.Find(next.Category.Id) is { State: DraftState.Writing } mine)
                                {
                                    KeepDraft(_draft.With(mine with { State = DraftState.Waiting }));
                                    work.Left.Insert(0, mine.Id);
                                }
                            continue;
                        }
                        failed++;
                        lock (_assistantSync)
                            if (_draft?.Find(next.Category.Id) is { State: DraftState.Writing } now)
                                KeepDraft(_draft.With(now with { State = now.Written ? DraftState.Ready : DraftState.Failed, Again = false, Error = ex.Args.GetValueOrDefault("reason") ?? "llm" }));
                        if (++inARow == DraftFailures) throw;
                    }
                    lock (_assistantSync) work.Done++;
                }
            }).ConfigureAwait(false);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            var typed = ex as ClipperException;
            if (typed?.Code != ErrorCodes.AssistantFailed) SafeLog(typed is null ? DiagnosticLevels.Error : DiagnosticLevels.Warning, typed?.Code ?? ErrorCodes.Unexpected, typed?.Args, typed?.Detail ?? ex.ToString());
            lock (_assistantSync) _draftError = typed?.Code == ErrorCodes.ModelsLlmLoadFailed ? "load" : typed?.Code == ErrorCodes.AssistantFailed ? typed.Args.GetValueOrDefault("reason") ?? "llm" : "other";
        }
        finally
        {
            try
            {
                lock (_assistantSync)
                {
                    if (_draftWork == work) _draftWork = null;
                    // What was not reached waits: «Parar» keeps what there is, and the rest can be written later. What was asked for meanwhile is the next writing's.
                    bool Dropped(DraftCategory c) => c.State == DraftState.Writing || c.Again && _draftWork?.Left.Contains(c.Id) != true;
                    if (_draft is { } draft && draft.Categories.Any(Dropped)) KeepDraft(draft with { Categories = [.. draft.Categories.Select(c => Dropped(c) ? Rested(c) : c)] });
                }
            }
            catch (ClipperException ex) { SafeLog(DiagnosticLevels.Warning, ex.Code, ex.Args, ex.Detail); }
            work.Stop.Dispose();
            Interlocked.Decrement(ref _questions);
            ReleaseForDraft();
            SafeLog(DiagnosticLevels.Info, EventCodes.AssistantDrafted, new Dictionary<string, string>
            {
                ["written"] = written.ToString(CultureInfo.InvariantCulture), ["failed"] = failed.ToString(CultureInfo.InvariantCulture), ["seconds"] = watch.Elapsed.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture),
            });
            RaiseAssistant(null);
            LetQuestionLlmGo();
        }
    }

    /// <summary>The next category asked for that is still wanted, marked as being written. With none left the work ends here, so one asked for from now on starts another.</summary>
    (TemplateDraft Draft, DraftCategory Category)? NextToWrite(DraftWork work)
    {
        lock (_assistantSync)
        {
            while (work.Left.Count > 0)
            {
                var id = work.Left[0];
                work.Left.RemoveAt(0);
                if (_draft?.Find(id) is not { } category || !category.On || category.State != DraftState.Waiting && !category.Again) continue;
                KeepDraft(_draft.With(category = category with { State = DraftState.Writing, Error = null }));
                return (_draft, category);
            }
            if (_draftWork == work) _draftWork = null;
            return null;
        }
    }

    /// <summary>A request of the draft with its own turn of the model, so a question goes in between two of them.</summary>
    async Task<AssistantAnswer> FillAsync(AssistantForm form, CancellationToken token)
    {
        using var held = await _assistant.EnterAsync(token).ConfigureAwait(false);
        return await _assistant.FillAsync(form, token).ConfigureAwait(false);
    }

    /// <summary>Asks until nothing is wrong with the answer; after the last time, what it has is kept with <paramref name="keep"/>. <paramref name="held"/>: the caller has the
    /// model's turn already.</summary>
    async Task<T?> FillAsync<T>(AssistantForm form, Func<string, T?> read, Func<T, string?> wrong, Func<T, T> keep, CancellationToken token, bool held = false) where T : class
    {
        T? best = null;
        for (var attempt = 1; ; attempt++)
        {
            var answer = held ? await _assistant.FillAsync(form, token).ConfigureAwait(false) : await FillAsync(form, token).ConfigureAwait(false);
            var got = read(answer.Content);
            var why = got is null ? "it is not the JSON asked for" : wrong(got);
            if (why is null) return got;
            best = got ?? best;
            if (attempt == DraftAttempts) return best is null ? null : keep(best);
            form = TemplateWriter.Again(form, answer.Content, why);
        }
    }

    /// <summary>One category: its texts in English, which are the ones that classify, and then in Spanish from them.</summary>
    async Task WriteCategoryAsync(TemplateDraft draft, DraftCategory category, CancellationToken token)
    {
        var others = draft.Categories.Where(c => c.Id != category.Id && c.On && c.Category.Texts.ContainsKey(Languages.English)).Select(c => (c.Name, c.Category.Texts[Languages.English])).ToList();
        var english = await FillAsync(TemplateWriter.TextsForm(category, draft.Categories.Where(c => c.On)), TemplateWriter.ReadTexts,
            a => TemplateWriter.WrongTexts(a, draft.Source, others), a => TemplateWriter.Kept(a, draft.Source), token).ConfigureAwait(false)
            ?? throw new ClipperException(ErrorCodes.AssistantFailed, "unreadable texts", ClipperException.Arg("reason", "unreadable"));
        var texts = new Dictionary<string, CategoryTextDto> { [Languages.English] = english.Text };
        // Without a readable Spanish the English is shown in both languages, as a text of mine is.
        if (await FillAsync(TemplateWriter.SpanishForm(english.Text), TemplateWriter.ReadSpanish, t => TemplateWriter.WrongSpanish(t, draft.Source), t => TemplateWriter.Kept(t, draft.Source), token).ConfigureAwait(false) is { } spanish)
            texts[Languages.Spanish] = spanish;
        // I4: and in the draft's language when it is another one Clipper writes in (German), shown in its rows; without it, the English.
        if (draft.Language is not (Languages.Spanish or Languages.English) && TemplateWriter.WritesIn(draft.Language)
            && await FillAsync(TemplateWriter.InterfaceForm(english.Text, draft.Language), TemplateWriter.ReadSpanish, t => TemplateWriter.WrongIn(t, draft.Language, draft.Source),
                t => TemplateWriter.Kept(t, draft.Source, draft.Language), token).ConfigureAwait(false) is { } inLanguage)
            texts[draft.Language] = inLanguage;
        lock (_assistantSync)
        {
            // Gone, or written by me meanwhile.
            if (_draft is not { } now || now.Id != draft.Id || now.Find(category.Id) is not { State: DraftState.Writing } mine) return;
            // What I had typed in it before its definition stays, over the model's.
            if (!mine.Again && mine.Category.Texts.TryGetValue(CategoryTexts.Own, out var own))
                texts = texts.ToDictionary(t => t.Key, t => new CategoryTextDto(own.Definition.Length > 0 ? own.Definition : t.Value.Definition, own.Examples.Count > 0 ? own.Examples : t.Value.Examples, own.Exclude.Length > 0 ? own.Exclude : t.Value.Exclude));
            var kind = mine.KindOwn ? mine.Category.Kind : english.Kind;
            KeepDraft(now.With(mine with
            {
                Category = mine.Category with { Kind = kind, SoundGroups = mine.KindOwn ? mine.Category.SoundGroups : english.Sounds, Texts = texts },
                State = DraftState.Ready, From = DraftFrom.Model, By = ActiveModelOrNull(), Again = false, Error = null,
            }));
        }
    }

    // ------------------------------------------------------------------ the extraction waits

    /// <summary>The projects whose extraction waits paused for the draft, and how many things of the draft hold them (guarded by itself).</summary>
    readonly HashSet<Guid> _draftHeld = [];
    int _draftHolds;

    /// <summary>The open project's extraction waits paused while a list is read or a draft is written, rather than between each request and the next.</summary>
    void HoldForDraft()
    {
        lock (_draftHeld) _draftHolds++;
        PauseForDraft();
    }

    void PauseForDraft()
    {
        Guid? open;
        lock (_acquisitionSync) open = _openProject;
        if (open is not { } project) return;
        try
        {
            lock (_sync) if (ReadRun(ProjectFolder(project)) != ExtractionRun.Running) return;
            lock (_draftHeld) _draftHeld.Add(project);
            PauseExtraction(project);
        }
        catch (ClipperException ex) { SafeLog(DiagnosticLevels.Warning, ex.Code, ex.Args, ex.Detail); }
    }

    /// <summary>With nothing of the draft left to do, the extraction it paused goes on, unless something else changed it meanwhile.</summary>
    void ReleaseForDraft()
    {
        List<Guid> held;
        lock (_draftHeld)
        {
            if (--_draftHolds > 0) return;
            held = [.. _draftHeld];
            _draftHeld.Clear();
        }
        foreach (var project in held)
            try
            {
                lock (_sync)
                {
                    var folder = ProjectFolder(project);
                    if (ReadRun(folder) != ExtractionRun.Paused) continue;
                    // Clipper is closing: the extraction goes on when it opens again.
                    if (_assistantStop.IsCancellationRequested)
                    {
                        ProjectStore.WriteSetting(folder, ExtractionKey, ExtractionStarted);
                        continue;
                    }
                }
                ResumeExtraction(project);
            }
            catch (ClipperException)
            {
                // The project closed or its folder went away: there is nothing to resume.
            }
    }

    /// <summary>«Liberar memoria» stops the writing too, or the next category would load the model again. An extraction that waited for it stays paused, as one that was running does.</summary>
    void StopDraftForRelease()
    {
        lock (_draftHeld) _draftHeld.Clear();
        DraftWork? work;
        lock (_assistantSync) work = _draftWork;
        Cancel(work?.Stop);
    }

    /// <summary>I paused the project's work myself: it does not go on by itself when the draft ends.</summary>
    void PausedByHand(Guid projectId)
    {
        lock (_draftHeld) _draftHeld.Remove(projectId);
    }

    /// <summary>At closing: a list being read or a draft being written lets the extraction it paused go on the next time.</summary>
    async Task LetDraftEndAsync(TimeSpan most)
    {
        for (var until = Environment.TickCount64 + (long)most.TotalMilliseconds; Environment.TickCount64 < until; await Task.Delay(20).ConfigureAwait(false))
            lock (_draftHeld) if (_draftHolds == 0) return;
    }

    /// <summary>«Extraer» or «Reanudar» while the draft holds the model: the extraction waits, paused, and goes on when it ends.</summary>
    bool HeldByDraft(Guid projectId)
    {
        lock (_draftHeld)
        {
            if (_draftHolds == 0) return false;
            _draftHeld.Add(projectId);
            return true;
        }
    }

    // ------------------------------------------------------------------ what I change

    AssistantConversationDto Changed(Guid conversation)
    {
        RaiseAssistant(null);
        return GetAssistantConversation(conversation);
    }

    /// <summary>The template's name.</summary>
    public AssistantConversationDto RenameDraft(Guid conversation, Guid draftId, string requested)
    {
        var name = CategoryNames.ValidateTemplate(requested);
        lock (_sync) EnsureTemplateNameFree(name, except: null);
        lock (_assistantSync) KeepDraft(RequireDraft(draftId) with { Name = name });
        return Changed(conversation);
    }

    /// <summary>A category's mark, or its name, kind, sounds and texts, with the rules of Categorías: a text of mine stands for both languages (D70).</summary>
    public AssistantConversationDto ChangeDraftCategory(Guid conversation, Guid draftId, string categoryId, AssistantDraftCategoryRequest request)
    {
        var write = false;
        lock (_assistantSync)
        {
            var draft = RequireDraft(draftId);
            var category = draft.Find(categoryId) ?? throw new ClipperException(ErrorCodes.CategoryNotFound, categoryId);
            if (request.On is { } on)
            {
                category = category with { On = on };
                // Marked while the others are being written, it is written with them.
                write = on && category.State == DraftState.Waiting && _draftWork is not null;
            }
            if (request.Change is { } change)
            {
                var after = TemplateContent.Update([.. draft.Categories.Select(c => c.Category)], categoryId, change with { Group = null, MultiSentence = null, Language = draft.Language }).First(c => c.Id == categoryId);
                var before = category.Category;
                category = category with { Category = after };
                if (after.Name != before.Name) category = category with { Listed = null };
                if (after.Kind != before.Kind || !after.SoundGroups.SequenceEqual(before.SoundGroups)) category = category with { KindOwn = true };
                if (after.Texts.ContainsKey(CategoryTexts.Own) && !ReferenceEquals(after.Texts, before.Texts))
                    category = category with { From = DraftFrom.Own, By = null, Again = false, Error = null, State = category.Written ? DraftState.Ready : category.State == DraftState.Writing ? DraftState.Writing : DraftState.Waiting };
            }
            KeepDraft(draft.With(category));
        }
        if (write) WriteCategories([categoryId]);
        return Changed(conversation);
    }

    /// <summary>«Escribir las que faltan», or «Escribir otra vez» of one, with a few words that say what it is.</summary>
    public AssistantConversationDto WriteDraft(Guid conversation, Guid draftId, AssistantDraftWriteRequest request)
    {
        if (AssistantBlocked() == "noModels") throw AssistantRefused("noModels");
        IReadOnlyList<string> ids;
        lock (_assistantSync)
        {
            var draft = RequireDraft(draftId);
            if (request.Category is { } id)
            {
                var category = draft.Find(id) ?? throw new ClipperException(ErrorCodes.CategoryNotFound, id);
                if (category.State != DraftState.Writing) KeepDraft(draft.With(ToWriteAgain(category, request.Words)));
                ids = [id];
            }
            else
            {
                KeepDraft(draft = draft with { Categories = [.. draft.Categories.Select(c => c is { On: true, State: DraftState.Failed } ? c with { State = DraftState.Waiting, Error = null } : c)] });
                ids = [.. draft.ToWrite.Select(c => c.Id)];
            }
        }
        WriteCategories(ids, first: request.Category is not null);
        return Changed(conversation);
    }

    static DraftCategory ToWriteAgain(DraftCategory category, string? words) => category with
    {
        On = true, State = DraftState.Waiting, Again = true, Error = null, About = words?.Trim() is { Length: > 0 } own ? own.Length > 300 ? own[..300] : own : category.About,
    };

    /// <summary>«Parar»: what is written stays, and the rest waits to be written.</summary>
    public AssistantConversationDto StopDraft(Guid conversation, Guid draftId)
    {
        DraftWork? work;
        lock (_assistantSync)
        {
            RequireDraft(draftId);
            work = _draftWork;
        }
        // Outside the lock: what waits for it may go on in this same thread, and takes the Engine's.
        Cancel(work?.Stop);
        return Changed(conversation);
    }

    // ------------------------------------------------------------------ created or discarded

    /// <summary>«Crear plantilla»: the marked ones that have their texts, in one write. In the draft's place stays what was done, with «Deshacer», which brings the draft back.</summary>
    public AssistantConversationDto CreateFromDraft(Guid conversation, Guid draftId)
    {
        TemplateDraft draft;
        lock (_assistantSync)
        {
            draft = RequireDraft(draftId);
            if (_draftWork is not null) throw AssistantRefused("writing");
        }
        IReadOnlyList<CategoryDto> categories = [.. draft.Chosen.Select(c => c.Category)];
        if (categories.Count == 0) throw AssistantRefused("nothing");
        var made = CreateTemplate(draft.Name, null, categories).Summary;
        lock (_assistantSync) if (_draft?.Id == draftId) KeepDraft(null);
        var content = ContentJson.Write(categories);
        var place = new AssistantPlaceDto(AssistantPages.Categories, TemplateId: made.Id);
        PutInPlace(conversation, draft, Tn("Assistant.Draft.Created", categories.Count, ("name", TextOf(made.Name))), "templates.draft_create",
            new AssistantUndo(() => TemplateNow(made.Id) is { } now && now.Name == made.Name && ContentJson.Write(now.Categories) == content && ProjectsWith(made.Id) == 0 && NoDraft(), () =>
            {
                DeleteTemplate(made.Id);
                return BringBack(draft);
            }), GoTo(place));
        return Changed(conversation);
    }

    /// <summary>«Descartar», with its «Deshacer» while the conversation lasts.</summary>
    public AssistantConversationDto DiscardDraft(Guid conversation, Guid draftId)
    {
        TemplateDraft draft;
        DraftWork? work;
        lock (_assistantSync)
        {
            draft = RequireDraft(draftId);
            draft = draft with { Categories = [.. draft.Categories.Select(Rested)] };
            work = _draftWork;
            KeepDraft(null);
        }
        Cancel(work?.Stop);
        PutInPlace(conversation, draft, Tx("Assistant.Draft.Discarded", ("name", TextOf(draft.Name))), "templates.draft_discard", new AssistantUndo(NoDraft, () => BringBack(draft)), null);
        return Changed(conversation);
    }

    bool NoDraft() { lock (_assistantSync) return _draft is null; }

    Task BringBack(TemplateDraft draft)
    {
        lock (_assistantSync)
        {
            KeepDraft(draft);
            _draftError = null;
        }
        return Task.CompletedTask;
    }

    /// <summary>What was done with the draft, in the place where it was: the card of an action already done, before the draft that «Deshacer» would bring back.</summary>
    void PutInPlace(Guid conversation, TemplateDraft draft, AssistantTextDto done, string verb, AssistantUndo undo, AssistantLinkDto? link)
    {
        var action = new AssistantAction { Verb = verb, Written = $"{(verb == "templates.draft_create" ? "create" : "discard")} the drafted template \"{draft.Name}\"", Title = done, Button = Button("Create"), Done = done, Look = () => "", Do = (_, _) => Task.FromResult(new AssistantResult()) };
        var step = new AssistantStep(action) { State = AssistantStepState.Done, Done = done, Undo = undo };
        List<AssistantPiece> pieces = [new(null, new AssistantCard(null, false, [step]) { Open = false })];
        if (link is not null) pieces.Add(new(new AssistantBlockDto(Link: link)));
        Log(DiagnosticLevels.Info, EventCodes.AssistantActed, new Dictionary<string, string> { ["action"] = verb, ["outcome"] = "done" });
        lock (_assistantSync)
        {
            if (!_talks.TryGetValue(conversation, out var talk) || talk.Turns.LastOrDefault(t => t.Blocks.Any(b => b.Draft == draft.Id)) is not { } turn) return;
            var at = turn.Blocks.FindLastIndex(b => b.Draft == draft.Id);
            turn.Blocks = [.. turn.Blocks[..at], .. pieces, .. turn.Blocks[at..]];
        }
    }

    // ------------------------------------------------------------------ changes in words

    /// <summary>Whether the message changes the draft this conversation shows («junta las dos de la definitiva en una»), and then its answer. It is a request of its own, before the first
    /// one, so without a draft a question is asked as always.</summary>
    async Task<bool> ChangeInWordsAsync(AssistantTalk talk, AssistantAsked turn, CancellationToken token)
    {
        TemplateDraft draft;
        lock (_assistantSync)
        {
            if (turn.Pasted is not null || !AssistantWritesFreely() || _draft is not { } there || !talk.Turns.Any(Shows)) return false;
            draft = there;
        }
        var answer = await _assistant.FillAsync(TemplateWriter.ChangeForm(turn.Question, draft), token).ConfigureAwait(false);
        var changes = TemplateWriter.ReadChanges(answer.Content, draft.Categories.Count);
        if (changes.Count == 0) return false;
        token.ThrowIfCancellationRequested();
        var said = new List<AssistantTextDto>();
        var write = new List<string>();
        foreach (var change in changes) said.Add(Apply(draft, change, write));
        WriteCategories(write, first: true);
        lock (_assistantSync)
        {
            List<AssistantPiece> blocks = [.. said.DistinctBy(s => s.Key + string.Join('|', s.Values?.Values.Select(v => v.Text) ?? [])).Select(Say)];
            if (_draft is { } now) blocks.Add(DraftPiece(now));
            turn.Blocks = blocks;
            turn.Told = "changed the draft of the template: " + answer.Content.Replace('\n', ';');
            turn.State = AssistantTurnState.Done;
        }
        return true;
    }

    /// <summary>One change, over <paramref name="seen"/>'s numbers and on the draft as it is now, and how Clipper says it. Nothing is lost: a category that is joined or left out stays without its mark.</summary>
    AssistantTextDto Apply(TemplateDraft seen, DraftChange change, List<string> write)
    {
        if (change.Op == DraftChange.Title)
            try
            {
                var name = CategoryNames.ValidateTemplate(change.Name);
                lock (_sync) EnsureTemplateNameFree(name, except: null);
                lock (_assistantSync) if (_draft is { } titled) KeepDraft(titled with { Name = name });
                return Tx("Assistant.Draft.Did.Title", ("name", TextOf(name)));
            }
            catch (ClipperException ex) { return ErrorText(ex); }
        lock (_assistantSync)
        {
            if (_draft is not { } draft || draft.Id != seen.Id) return Tx("Assistant.Card.Changed.Title");
            var chosen = change.Numbers.Select(n => draft.Find(seen.Categories[n - 1].Id)).OfType<DraftCategory>().ToList();
            var one = chosen.FirstOrDefault();
            IReadOnlyCollection<string> Names(string? except = null) => [.. draft.Categories.Where(c => c.Id != except).Select(c => c.Name)];
            switch (change.Op)
            {
                case DraftChange.Create: return Tn("Assistant.Draft.Did.Create", draft.Chosen.Count);
                case DraftChange.Discard: return Tx("Assistant.Draft.Did.Discard");
                case DraftChange.Off when one is not null:
                    KeepDraft(draft.With(one with { On = false }));
                    return Tx("Assistant.Draft.Did.Off", ("name", CodeOf(one.Name)));
                case DraftChange.On when one is not null:
                    KeepDraft(draft.With(one with { On = true }));
                    if (one.State == DraftState.Waiting) write.Add(one.Id);
                    return Tx("Assistant.Draft.Did.On", ("name", CodeOf(one.Name)));
                case DraftChange.Rename when one is not null && DraftRules.Clean(change.Name!) is { Length: > 0 } clean:
                    var renamed = DraftRules.Unique(clean, Names(one.Id));
                    KeepDraft(draft.With(one with { Category = one.Category with { Name = renamed }, Listed = null }));
                    return Tx("Assistant.Draft.Did.Rename", ("from", CodeOf(one.Name)), ("to", CodeOf(renamed)));
                case DraftChange.Rewrite when one is not null:
                    KeepDraft(draft.With(ToWriteAgain(one, change.Words)));
                    write.Add(one.Id);
                    return Tx("Assistant.Draft.Did.Rewrite", ("name", CodeOf(one.Name)));
                case DraftChange.Join when chosen.Count > 1:
                {
                    if (draft.Categories.Count >= DraftRules.MaxCategories * 2) return Tx("Assistant.Draft.Did.Full");
                    var kind = chosen.Select(c => c.Category.Kind).Distinct().ToList() is [var same] ? same : CategoryKinds.SpeechOrSound;
                    IReadOnlyList<string> sounds = [.. SoundGroups.All.Where(s => chosen.Any(c => c.Category.SoundGroups.Contains(s)))];
                    var item = new ListedCategory(change.Name ?? one!.Name, kind, sounds, string.Join(" ", chosen.Select(c => c.About.Length > 0 ? c.About : TemplateContent.TextFor(c.Category, Languages.English).Definition)));
                    var joined = NewCategory(item, null, Names()) with { Listed = null };
                    var list = draft.Categories.Select(c => chosen.Any(x => x.Id == c.Id) ? c with { On = false } : c).ToList();
                    list.Insert(list.FindIndex(c => c.Id == one!.Id), joined);
                    KeepDraft(draft with { Categories = list });
                    write.Add(joined.Id);
                    return Tx("Assistant.Draft.Did.Join", ("names", TextOf(string.Join(", ", chosen.Select(c => $"«{c.Name}»")))), ("name", CodeOf(joined.Name)));
                }
                case DraftChange.Add:
                {
                    if (draft.Categories.Count >= DraftRules.MaxCategories * 2) return Tx("Assistant.Draft.Did.Full");
                    var suggestion = change.Words is null ? SuggestionNamed(change.Name!) : null;
                    if (suggestion is not null && draft.Categories.Any(c => c.From == DraftFrom.Suggestion && c.By == suggestion.Id)) suggestion = null;
                    var added = NewCategory(new ListedCategory(change.Name!, CategoryKinds.Speech, [], change.Words ?? change.Name!), suggestion, Names()) with { Listed = null };
                    KeepDraft(draft with { Categories = [.. draft.Categories, added] });
                    if (suggestion is null) write.Add(added.Id);
                    return Tx("Assistant.Draft.Did.Add", ("name", CodeOf(added.Name)));
                }
                default: return Tx("Assistant.Refuse.Which.Category");
            }
        }
    }

    /// <summary>«Or» in the languages the suggestions' labels are in, as they join two names in one.</summary>
    static readonly IReadOnlyDictionary<string, string[]> OrWords = new Dictionary<string, string[]>
    {
        ["es"] = ["o", "u"], ["en"] = ["or"], ["fr"] = ["ou"], ["de"] = ["oder"], ["it"] = ["o", "oppure"], ["pt-BR"] = ["ou"], ["pt-PT"] = ["ou"], ["nl"] = ["of"], ["pl"] = ["lub", "albo"], ["cs"] = ["nebo"],
        ["sk"] = ["alebo"], ["sv"] = ["eller"], ["da"] = ["eller"], ["nb"] = ["eller"], ["no"] = ["eller"], ["fi"] = ["tai"], ["hu"] = ["vagy"], ["ro"] = ["sau"], ["tr"] = ["veya", "ya da"], ["ru"] = ["или"],
        ["uk"] = ["або", "чи"], ["bg"] = ["или"], ["el"] = ["ή"], ["id"] = ["atau"], ["vi"] = ["hoặc"], ["hr"] = ["ili"], ["ca"] = ["o"],
    };

    /// <summary>The names a label joins: none when it is a single one.</summary>
    static IReadOnlyList<string> Joined(string label, string language)
    {
        var parts = label.Split(" / ", StringSplitOptions.TrimEntries).ToList();
        foreach (var or in OrWords.GetValueOrDefault(language) ?? []) parts = [.. parts.SelectMany(p => p.Split($" {or} ", StringSplitOptions.TrimEntries))];
        return parts.Count > 1 ? parts : [];
    }

    /// <summary>Clipper's suggestion of that name, by any of its names in either language (D73).</summary>
    static CategorySuggestionDto? SuggestionNamed(string name)
    {
        var key = AssistantLanguage.Key(name);
        return CategorySuggestions.All.Suggestions.FirstOrDefault(s => AssistantLanguage.Key(s.Name) == key || s.Aliases.Any(a => AssistantLanguage.Key(a) == key) || s.Label.Values.Any(l => AssistantLanguage.Key(l) == key))
            // M9.5: «insultar» is «Insultar o burlarse»: a label that joins two with «or» is each of them, when only one suggestion says so.
            ?? (CategorySuggestions.All.Suggestions.Where(s => s.Label.Any(l => Joined(l.Value, l.Key).Any(part => AssistantLanguage.Key(part) == key))).Take(2).ToList() is [var only] ? only : null);
    }
}
