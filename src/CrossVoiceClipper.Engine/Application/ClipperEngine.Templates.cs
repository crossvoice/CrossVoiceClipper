using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Categories;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>Slice S2: the global category templates (D12, D21, D28, D70–D72). Every template is
/// edited in a draft that saves itself and is published as a new version. Built-in templates come
/// with Clipper and cannot be renamed or deleted; a later Clipper improves one on its own unless the
/// user edited it, and then the user chooses (D72). Projects keep their own copy, so no template
/// change reaches a project until the user updates it.</summary>
public sealed partial class ClipperEngine
{
    readonly IReadOnlyList<BuiltInTemplate> _builtIns;

    /// <summary>Brings the built-in templates up to this Clipper's versions (D72). A template the
    /// database lacks is published; a newer version is published on its own when the user never
    /// edited the template, and otherwise waits for the user's choice.</summary>
    void SyncBuiltInTemplates()
    {
        var stored = _app.ListTemplates().ToDictionary(t => t.Id);
        var now = _time.GetUtcNow();
        foreach (var builtIn in _builtIns)
        {
            if (!stored.TryGetValue(builtIn.Id, out var row))
            {
                _app.InsertTemplate(new TemplateRow(builtIn.Id, builtIn.Name, true, null, now, BuiltInVersion: builtIn.Version, BuiltInBase: 1),
                    1, builtIn.Categories, now);
                continue;
            }
            if (row.Name != builtIn.Name) _app.RenameTemplate(builtIn.Id, builtIn.Name);
            if (row.LatestVersion is not int latest)
            {
                // Its versions are gone (a damaged database): publish this Clipper's again.
                _app.PublishBuiltIn(builtIn.Id, 1, builtIn.Categories, now, builtIn.Version, dropDraft: false);
                LogBuiltIn(EventCodes.BuiltInTemplateUpdated, builtIn);
                continue;
            }
            if (builtIn.Version <= (row.BuiltInVersion ?? 0)) continue;
            if (!IsEdited(row))
            {
                // Also when an earlier start left it waiting and the user's edits are gone since.
                _app.PublishBuiltIn(builtIn.Id, latest + 1, builtIn.Categories, now, builtIn.Version, dropDraft: false);
                LogBuiltIn(EventCodes.BuiltInTemplateUpdated, builtIn);
            }
            else if (row.BuiltInPending != builtIn.Version)
            {
                _app.SetBuiltInState(builtIn.Id, row.BuiltInVersion, row.BuiltInBase, builtIn.Version);
                LogBuiltIn(EventCodes.BuiltInTemplateUpdateAvailable, builtIn);
            }
        }
    }

    /// <summary>The user changed a built-in template: it has a draft, or its latest version is not
    /// the one Clipper published (D72).</summary>
    static bool IsEdited(TemplateRow row) => row.HasDraft || row.LatestVersion != (row.BuiltInBase ?? row.LatestVersion);

    /// <summary>A Clipper version waiting for a template whose edits are gone (its draft was
    /// discarded) is published on its own, as it would have been without the edits (review of
    /// D72–D74, finding 6).</summary>
    void PublishPendingIfUnedited(string templateId)
    {
        var row = RequireTemplate(templateId);
        var builtIn = _builtIns.FirstOrDefault(b => b.Id == row.Id);
        if (builtIn is null || row.BuiltInPending is null || row.LatestVersion is not int latest || IsEdited(row)) return;
        _app.PublishBuiltIn(row.Id, latest + 1, builtIn.Categories, _time.GetUtcNow(), builtIn.Version, dropDraft: false);
        LogBuiltIn(EventCodes.BuiltInTemplateUpdated, builtIn);
    }

    void LogBuiltIn(string code, BuiltInTemplate builtIn) =>
        Log(DiagnosticLevels.Info, code, new Dictionary<string, string> { ["name"] = builtIn.Name, ["version"] = builtIn.Version.ToString() });

    /// <summary>«Usar la de Clipper» (D72): this Clipper's version of an edited built-in template is
    /// published as its next version, and the draft is dropped.</summary>
    public TemplateDetailDto AcceptBuiltInUpdate(string templateId)
    {
        lock (_sync)
        {
            var template = RequireTemplate(templateId);
            var builtIn = _builtIns.FirstOrDefault(b => b.Id == template.Id);
            if (builtIn is null || template.BuiltInPending is null) return Detail(template);
            var next = (template.LatestVersion ?? 0) + 1;
            _app.PublishBuiltIn(template.Id, next, builtIn.Categories, _time.GetUtcNow(), builtIn.Version, dropDraft: true);
            LogBuiltIn(EventCodes.BuiltInTemplateUpdateAccepted, builtIn);
            Raise(HostEventKinds.TemplatesChanged);
            return Detail(RequireTemplate(templateId));
        }
    }

    /// <summary>«Mantener la mía» (D72): the user's version stays; a later Clipper version asks again.</summary>
    public TemplateDetailDto KeepBuiltInEdits(string templateId)
    {
        lock (_sync)
        {
            var template = RequireTemplate(templateId);
            if (template.BuiltInPending is int pending)
            {
                _app.SetBuiltInState(template.Id, pending, template.BuiltInBase, null);
                var builtIn = _builtIns.FirstOrDefault(b => b.Id == template.Id);
                if (builtIn is not null) LogBuiltIn(EventCodes.BuiltInTemplateUpdateKept, builtIn);
                Raise(HostEventKinds.TemplatesChanged);
            }
            return Detail(RequireTemplate(templateId));
        }
    }

    public CategorySuggestionsDto GetCategorySuggestions() => CategorySuggestions.All;

    /// <summary>Fills a category of the draft with a suggestion (D73).</summary>
    public TemplateDetailDto ApplySuggestion(string templateId, string categoryId, string suggestionId)
    {
        lock (_sync)
        {
            var template = RequireTemplate(templateId);
            var suggestion = CategorySuggestions.All.Suggestions.FirstOrDefault(s => s.Id == suggestionId)
                ?? throw new ClipperException(ErrorCodes.InvalidRequest, "suggestion " + suggestionId);
            var (baseVersion, categories) = Editable(template);
            SaveOrDrop(template, baseVersion, TemplateContent.ApplySuggestion(categories, categoryId, suggestion));
            Raise(HostEventKinds.TemplatesChanged);
            return Detail(RequireTemplate(templateId));
        }
    }

    public IReadOnlyList<TemplateSummaryDto> ListTemplates()
    {
        lock (_sync)
        {
            var usage = TemplateUsage();
            return _app.ListTemplates().Select(t => Summary(t, usage)).ToList();
        }
    }

    public TemplateDetailDto GetTemplate(string id)
    {
        lock (_sync) return Detail(RequireTemplate(id));
    }

    /// <summary>A new user template: empty (a draft with no categories yet), or a published copy
    /// of another template's latest version.</summary>
    public TemplateDetailDto CreateTemplate(TemplateCreateRequest request)
    {
        lock (_sync)
        {
            var name = CategoryNames.ValidateTemplate(request.Name);
            EnsureTemplateNameFree(name, except: null);
            var now = _time.GetUtcNow();
            var id = Guid.NewGuid().ToString("N");
            if (request.CopyFrom is { } sourceId)
            {
                var source = RequireTemplate(sourceId);
                var latest = _app.LatestVersion(source.Id) ?? throw new ClipperException(ErrorCodes.TemplateNotPublished, source.Id, ClipperException.Arg("name", source.Name));
                _app.InsertTemplate(new TemplateRow(id, name, false, source.Name, now), 1, latest.Categories, now);
            }
            else
            {
                _app.InsertTemplate(new TemplateRow(id, name, false, null, now), null, null, now);
                _app.SaveDraft(id, null, [], now);
            }
            Log(DiagnosticLevels.Info, EventCodes.TemplateCreated, ClipperException.Arg("name", name));
            Raise(HostEventKinds.TemplatesChanged);
            return Detail(RequireTemplate(id));
        }
    }

    public TemplateDetailDto RenameTemplate(string id, string requestedName)
    {
        lock (_sync)
        {
            var template = NotBuiltIn(RequireTemplate(id));
            var name = CategoryNames.ValidateTemplate(requestedName);
            if (name != template.Name)
            {
                EnsureTemplateNameFree(name, except: id);
                _app.RenameTemplate(id, name);
                Log(DiagnosticLevels.Info, EventCodes.TemplateRenamed, new Dictionary<string, string> { ["from"] = template.Name, ["to"] = name });
                Raise(HostEventKinds.TemplatesChanged);
            }
            return Detail(RequireTemplate(id));
        }
    }

    /// <summary>Deletes a user template. Projects that use it keep their copy and stop
    /// receiving versions (D70).</summary>
    public void DeleteTemplate(string id)
    {
        lock (_sync)
        {
            var template = NotBuiltIn(RequireTemplate(id));
            _app.DeleteTemplate(id);
            if (_app.Get(AppStore.KeyLastTemplate) == id) _app.Set((AppStore.KeyLastTemplate, BuiltInTemplates.GameCommunication));
            Log(DiagnosticLevels.Info, EventCodes.TemplateDeleted, ClipperException.Arg("name", template.Name));
            Raise(HostEventKinds.TemplatesChanged);
        }
    }

    public CategoryAddedDto AddCategory(string templateId, CategoryAddRequest request)
    {
        lock (_sync)
        {
            var template = RequireTemplate(templateId);
            var (baseVersion, categories) = Editable(template);
            var (updated, id) = TemplateContent.Add(categories, request.Name, request.Group);
            SaveOrDrop(template, baseVersion, updated);
            Raise(HostEventKinds.TemplatesChanged);
            return new CategoryAddedDto(Detail(RequireTemplate(templateId)), id);
        }
    }

    public TemplateDetailDto UpdateCategory(string templateId, string categoryId, CategoryUpdateRequest request)
    {
        lock (_sync)
        {
            var template = RequireTemplate(templateId);
            var (baseVersion, categories) = Editable(template);
            SaveOrDrop(template, baseVersion, TemplateContent.Update(categories, categoryId, request));
            Raise(HostEventKinds.TemplatesChanged);
            return Detail(RequireTemplate(templateId));
        }
    }

    public TemplateDetailDto RemoveCategory(string templateId, string categoryId)
    {
        lock (_sync)
        {
            var template = RequireTemplate(templateId);
            var (baseVersion, categories) = Editable(template);
            SaveOrDrop(template, baseVersion, TemplateContent.Remove(categories, categoryId));
            Raise(HostEventKinds.TemplatesChanged);
            return Detail(RequireTemplate(templateId));
        }
    }

    public TemplateDetailDto RestoreCategory(string templateId, string categoryId)
    {
        lock (_sync)
        {
            var template = RequireTemplate(templateId);
            var (baseVersion, categories) = Editable(template);
            var published = _app.LatestVersion(template.Id)?.Categories ?? [];
            SaveOrDrop(template, baseVersion, TemplateContent.Restore(categories, published, categoryId));
            Raise(HostEventKinds.TemplatesChanged);
            return Detail(RequireTemplate(templateId));
        }
    }

    /// <summary>Publishes the draft as the next version (D21). A draft with no change is simply
    /// dropped. No project changes until the user updates it.</summary>
    public TemplateDetailDto PublishTemplate(string templateId)
    {
        lock (_sync)
        {
            var template = RequireTemplate(templateId);
            var draft = _app.GetDraft(template.Id);
            if (draft is null) return Detail(template);
            var latest = _app.LatestVersion(template.Id);
            if (latest is { } current && TemplateContent.SameContent(current.Categories, draft.Categories))
            {
                _app.DeleteDraft(template.Id);
            }
            else
            {
                TemplateContent.ValidateForPublish(draft.Categories);
                var version = (latest?.Version ?? 0) + 1;
                _app.Publish(template.Id, version, draft.Categories, _time.GetUtcNow());
                Log(DiagnosticLevels.Info, EventCodes.TemplatePublished,
                    new Dictionary<string, string> { ["name"] = template.Name, ["version"] = version.ToString() });
            }
            Raise(HostEventKinds.TemplatesChanged);
            return Detail(RequireTemplate(templateId));
        }
    }

    public TemplateDetailDto DiscardDraft(string templateId)
    {
        lock (_sync)
        {
            var template = RequireTemplate(templateId);
            if (template.HasDraft && template.LatestVersion is not null)
            {
                _app.DeleteDraft(template.Id);
                Log(DiagnosticLevels.Info, EventCodes.TemplateDraftDiscarded, ClipperException.Arg("name", template.Name));
                PublishPendingIfUnedited(template.Id);
                Raise(HostEventKinds.TemplatesChanged);
            }
            else if (template.HasDraft)
            {
                // A template never published has only its draft: discarding empties it.
                _app.SaveDraft(template.Id, null, [], _time.GetUtcNow());
                Raise(HostEventKinds.TemplatesChanged);
            }
            return Detail(RequireTemplate(templateId));
        }
    }

    // ------------------------------------------------------------------ helpers

    TemplateRow RequireTemplate(string id) =>
        _app.GetTemplate(id) ?? throw new ClipperException(ErrorCodes.TemplateNotFound, id);

    /// <summary>Built-in templates are edited but not renamed or deleted (D72).</summary>
    static TemplateRow NotBuiltIn(TemplateRow template) =>
        template.BuiltIn ? throw new ClipperException(ErrorCodes.TemplateReadOnly, template.Id, ClipperException.Arg("name", template.Name)) : template;

    /// <summary>The categories an edit starts from: the draft, or a new draft from the latest version.</summary>
    (int? BaseVersion, IReadOnlyList<CategoryDto> Categories) Editable(TemplateRow template)
    {
        if (_app.GetDraft(template.Id) is { } draft) return (draft.BaseVersion, draft.Categories);
        var latest = _app.LatestVersion(template.Id);
        return (latest?.Version, latest?.Categories ?? []);
    }

    /// <summary>Saves a draft, or drops it when it is back to the latest version (review
    /// finding 6), so no draft without changes stays marked.</summary>
    void SaveOrDrop(TemplateRow template, int? baseVersion, IReadOnlyList<CategoryDto> categories)
    {
        if (_app.LatestVersion(template.Id) is { } latest && TemplateContent.SameContent(latest.Categories, categories)) _app.DeleteDraft(template.Id);
        else _app.SaveDraft(template.Id, baseVersion, categories, _time.GetUtcNow());
    }

    void EnsureTemplateNameFree(string name, string? except)
    {
        if (_app.ListTemplates().Any(t => t.Id != except && CategoryNames.Same(t.Name, name)))
            throw new ClipperException(ErrorCodes.TemplateNameTaken, name, ClipperException.Arg("name", name));
    }

    TemplateDetailDto Detail(TemplateRow template)
    {
        var latest = _app.LatestVersion(template.Id);
        var draft = _app.GetDraft(template.Id);
        var published = latest?.Categories ?? [];
        var shown = draft?.Categories ?? published;
        var changes = new Dictionary<string, string>();
        var removed = new List<CategoryDto>();
        if (draft is not null)
        {
            foreach (var change in TemplateContent.Diff(published, draft.Categories))
            {
                if (change.Change == CategoryChanges.Removed) removed.Add(change.Before!);
                else changes[change.CategoryId] = change.Change;
            }
        }
        return new TemplateDetailDto(Summary(template, TemplateUsage()), shown, changes, removed);
    }

    TemplateSummaryDto Summary(TemplateRow template, IReadOnlyDictionary<string, List<int>> usage)
    {
        var versions = usage.GetValueOrDefault(template.Id) ?? [];
        // The published version's categories; a template never published counts its draft.
        var count = _app.LatestVersion(template.Id)?.Categories.Count ?? _app.GetDraft(template.Id)?.Categories.Count ?? 0;
        return new TemplateSummaryDto(template.Id, template.Name, template.BuiltIn, template.LatestVersion, template.HasDraft, count,
            template.BasedOn, versions.Count, versions.Count(v => v < (template.LatestVersion ?? 0)), template.BuiltInPending);
    }

    /// <summary>Which versions of each template the projects of the library use. An
    /// unavailable library counts as no projects. The answer is kept until a project or the
    /// library changes, or the project list is read again, so editing a template does not scan
    /// every project on each keystroke.</summary>
    IReadOnlyDictionary<string, List<int>> TemplateUsage()
    {
        if (_usage is { } cached) return cached;
        var root = ConfiguredRoot();
        if (root is null || !Directory.Exists(root)) return new Dictionary<string, List<int>>();
        try
        {
            return RememberUsage(Scan(root));
        }
        catch (ClipperException)
        {
            return new Dictionary<string, List<int>>();
        }
    }

    IReadOnlyDictionary<string, List<int>>? _usage;

    IReadOnlyDictionary<string, List<int>> RememberUsage(IEnumerable<ScannedProject> projects) =>
        _usage = projects.Where(p => p.Record?.Template is not null)
            .GroupBy(p => p.Record!.Template!.TemplateId)
            .ToDictionary(g => g.Key, g => g.Select(p => p.Record!.Template!.Version).ToList());
}
