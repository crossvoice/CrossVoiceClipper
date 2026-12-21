using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Categories;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>Slice S2: the global category templates (D12, D28, D70–D72). Templates have no
/// versions or drafts (D83): every edit is saved at once and reaches every project that uses the
/// template. Built-in templates come with Clipper and cannot be renamed or deleted; a later Clipper
/// improves one on its own unless the user edited it, and then the user chooses (D72).</summary>
public sealed partial class ClipperEngine
{
    readonly IReadOnlyList<BuiltInTemplate> _builtIns;

    /// <summary>Brings the built-in templates up to this Clipper's versions (D72). A template the
    /// database lacks is added; a newer version applies on its own when the user never edited the
    /// template, and otherwise waits for the user's choice.</summary>
    void SyncBuiltInTemplates()
    {
        var stored = _app.ListTemplates().ToDictionary(t => t.Id);
        var now = _time.GetUtcNow();
        foreach (var builtIn in _builtIns)
        {
            if (!stored.TryGetValue(builtIn.Id, out var row))
            {
                _app.InsertTemplate(new TemplateRow(builtIn.Id, builtIn.Name, true, null, now, builtIn.Categories, BuiltInVersion: builtIn.Version), now);
                continue;
            }
            if (row.Name != builtIn.Name) _app.RenameTemplate(builtIn.Id, builtIn.Name);
            if (row.Categories.Count == 0 && !row.BuiltInEdited)
            {
                // Its categories are gone (a damaged database): this Clipper's come back.
                _app.ApplyBuiltIn(builtIn.Id, builtIn.Categories, builtIn.Version, now);
                LogBuiltIn(EventCodes.BuiltInTemplateUpdated, builtIn);
                continue;
            }
            if (builtIn.Version <= (row.BuiltInVersion ?? 0)) continue;
            if (!row.BuiltInEdited)
            {
                _app.ApplyBuiltIn(builtIn.Id, builtIn.Categories, builtIn.Version, now);
                TidyProjects(builtIn.Id, row.Categories, builtIn.Categories);
                LogBuiltIn(EventCodes.BuiltInTemplateUpdated, builtIn);
            }
            else if (row.BuiltInPending != builtIn.Version)
            {
                _app.SetBuiltInState(builtIn.Id, row.BuiltInVersion, builtIn.Version);
                LogBuiltIn(EventCodes.BuiltInTemplateUpdateAvailable, builtIn);
            }
        }
    }

    void LogBuiltIn(string code, BuiltInTemplate builtIn) =>
        Log(DiagnosticLevels.Info, code, new Dictionary<string, string> { ["name"] = builtIn.Name, ["version"] = builtIn.Version.ToString() });

    /// <summary>«Usar la de Clipper» (D72): this Clipper's version of an edited built-in template
    /// replaces the user's categories, in every project that uses it.</summary>
    public TemplateDetailDto AcceptBuiltInUpdate(string templateId)
    {
        lock (_sync)
        {
            var template = RequireTemplate(templateId);
            var builtIn = _builtIns.FirstOrDefault(b => b.Id == template.Id);
            if (builtIn is null || template.BuiltInPending is null) return Detail(template);
            _app.ApplyBuiltIn(template.Id, builtIn.Categories, builtIn.Version, _time.GetUtcNow());
            TidyProjects(template.Id, template.Categories, builtIn.Categories);
            LogBuiltIn(EventCodes.BuiltInTemplateUpdateAccepted, builtIn);
            Raise(HostEventKinds.TemplatesChanged);
            return Detail(RequireTemplate(templateId));
        }
    }

    /// <summary>«Mantener la mía» (D72): the user's categories stay; a later Clipper version asks again.</summary>
    public TemplateDetailDto KeepBuiltInEdits(string templateId)
    {
        lock (_sync)
        {
            var template = RequireTemplate(templateId);
            if (template.BuiltInPending is int pending)
            {
                _app.SetBuiltInState(template.Id, pending, null);
                var builtIn = _builtIns.FirstOrDefault(b => b.Id == template.Id);
                if (builtIn is not null) LogBuiltIn(EventCodes.BuiltInTemplateUpdateKept, builtIn);
                Raise(HostEventKinds.TemplatesChanged);
            }
            return Detail(RequireTemplate(templateId));
        }
    }

    public CategorySuggestionsDto GetCategorySuggestions() => CategorySuggestions.All;

    /// <summary>Fills a category with a suggestion (D73).</summary>
    public TemplateDetailDto ApplySuggestion(string templateId, string categoryId, string suggestionId)
    {
        lock (_sync)
        {
            var template = RequireTemplate(templateId);
            var suggestion = CategorySuggestions.All.Suggestions.FirstOrDefault(s => s.Id == suggestionId)
                ?? throw new ClipperException(ErrorCodes.InvalidRequest, "suggestion " + suggestionId);
            Save(template, TemplateContent.ApplySuggestion(template.Categories, categoryId, suggestion));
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

    /// <summary>A new user template: empty, or a copy of another template's categories, which keep
    /// their identities.</summary>
    public TemplateDetailDto CreateTemplate(TemplateCreateRequest request)
    {
        lock (_sync)
        {
            var source = request.CopyFrom is { } sourceId ? RequireTemplate(sourceId) : null;
            return CreateTemplate(request.Name, source?.Name, source?.Categories ?? []);
        }
    }

    /// <summary>A new user template with its categories, in one write.</summary>
    TemplateDetailDto CreateTemplate(string requestedName, string? basedOn, IReadOnlyList<CategoryDto> categories)
    {
        lock (_sync)
        {
            var name = CategoryNames.ValidateTemplate(requestedName);
            EnsureTemplateNameFree(name, except: null);
            var now = _time.GetUtcNow();
            var id = Guid.NewGuid().ToString("N");
            _app.InsertTemplate(new TemplateRow(id, name, false, basedOn, now, categories), now);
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
                // The projects keep the name, to name the template if it is deleted (D83).
                ForEachLinkedProject(id, (project, _) => ProjectStore.SetTemplateName(project.Folder, name));
                Log(DiagnosticLevels.Info, EventCodes.TemplateRenamed, new Dictionary<string, string> { ["from"] = template.Name, ["to"] = name });
                Raise(HostEventKinds.TemplatesChanged);
            }
            return Detail(RequireTemplate(id));
        }
    }

    /// <summary>Deletes a user template. Projects that use it keep their sources and settings and
    /// choose another template in «Ajustes del proyecto» (D83).</summary>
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

    /// <summary>Adds a category; projects that use the template look for it at once (D83).</summary>
    public CategoryAddedDto AddCategory(string templateId, CategoryAddRequest request)
    {
        lock (_sync)
        {
            var template = RequireTemplate(templateId);
            var (updated, id) = TemplateContent.Add(template.Categories, request.Name, request.Group);
            Save(template, updated);
            return new CategoryAddedDto(Detail(RequireTemplate(templateId)), id);
        }
    }

    public TemplateDetailDto UpdateCategory(string templateId, string categoryId, CategoryUpdateRequest request)
    {
        lock (_sync)
        {
            var template = RequireTemplate(templateId);
            Save(template, TemplateContent.Update(template.Categories, categoryId, request));
            return Detail(RequireTemplate(templateId));
        }
    }

    /// <summary>Removes a category from the template and so from every project that uses it (D83).
    /// A template that projects use keeps at least one category, so no project looks for nothing.</summary>
    public TemplateDetailDto RemoveCategory(string templateId, string categoryId)
    {
        lock (_sync)
        {
            var template = RequireTemplate(templateId);
            var category = template.Categories.FirstOrDefault(c => c.Id == categoryId)
                ?? throw new ClipperException(ErrorCodes.CategoryNotFound, categoryId);
            if (template.Categories.Count == 1 && FreshUsage().GetValueOrDefault(template.Id) > 0)
                throw new ClipperException(ErrorCodes.TemplateLastCategory, template.Id, ClipperException.Arg("name", template.Name));
            Save(template, TemplateContent.Remove(template.Categories, categoryId));
            Log(DiagnosticLevels.Info, EventCodes.TemplateCategoryRemoved,
                new Dictionary<string, string> { ["template"] = template.Name, ["name"] = category.Name });
            return Detail(RequireTemplate(templateId));
        }
    }

    // ------------------------------------------------------------------ helpers

    TemplateRow RequireTemplate(string id) =>
        _app.GetTemplate(id) ?? throw new ClipperException(ErrorCodes.TemplateNotFound, id);

    /// <summary>Built-in templates are edited but not renamed or deleted (D72).</summary>
    static TemplateRow NotBuiltIn(TemplateRow template) =>
        template.BuiltIn ? throw new ClipperException(ErrorCodes.TemplateReadOnly, template.Id, ClipperException.Arg("name", template.Name)) : template;

    /// <summary>Stores a template's new categories. An edit that changes nothing writes nothing. A
    /// built-in template counts as edited while it differs from this Clipper's version (D72): made
    /// equal to it again, for example by removing a category the user added, a later Clipper
    /// improves it on its own. A text the user retyped stays the user's own (D70), and while a newer
    /// Clipper version waits, the user chooses.</summary>
    void Save(TemplateRow template, IReadOnlyList<CategoryDto> categories)
    {
        if (ContentJson.Write(template.Categories) == ContentJson.Write(categories)) return;
        var builtIn = template.BuiltIn ? _builtIns.FirstOrDefault(b => b.Id == template.Id) : null;
        var edited = template.BuiltIn && (builtIn is null || template.BuiltInVersion != builtIn.Version || !TemplateContent.SameContent(categories, builtIn.Categories));
        _app.SaveContent(template.Id, categories, edited, _time.GetUtcNow());
        TidyProjects(template.Id, template.Categories, categories);
        Raise(HostEventKinds.TemplatesChanged);
    }

    /// <summary>After a change of which categories a template has (D83), in every project that uses
    /// it: a project with none of them on, before or after the change, gets all of them on, stored,
    /// so a category added later does not switch the others off again; otherwise the switches of
    /// categories that are gone go, so a category that comes back starts on. A project that cannot
    /// be written is tidied when it is next opened.</summary>
    void TidyProjects(string templateId, IReadOnlyList<CategoryDto> before, IReadOnlyList<CategoryDto> after)
    {
        var ids = after.Select(c => c.Id).ToHashSet();
        if (before.Count == after.Count && before.All(c => ids.Contains(c.Id))) return;
        ForEachLinkedProject(templateId, (project, link) =>
        {
            var startOver = ProjectSwitches.AllOff(before, link.Switches) || ProjectSwitches.AllOff(after, link.Switches);
            if (startOver || link.Switches.Keys.Any(id => !ids.Contains(id))) ProjectStore.TidySwitches(project.Folder, ids, startOver);
        });
    }

    /// <summary>Runs <paramref name="action"/> on every project of the library that uses the
    /// template. An unavailable library or a project that cannot be written is skipped.</summary>
    void ForEachLinkedProject(string templateId, Action<ScannedProject, ProjectTemplateLink> action)
    {
        var root = ConfiguredRoot();
        if (root is null || !Directory.Exists(root)) return;
        IReadOnlyList<ScannedProject> projects;
        try { projects = Scan(root); }
        catch (ClipperException) { return; }
        foreach (var project in projects)
        {
            if (project.Record?.Template is not { } link || link.TemplateId != templateId) continue;
            try { action(project, link); }
            catch (ClipperException) { }
        }
    }

    /// <summary>How many projects use each template, read from the library now: before a change that
    /// depends on it, a project copied in since the last list must count (review of D83, L8).</summary>
    IReadOnlyDictionary<string, int> FreshUsage()
    {
        _usage = null;
        return TemplateUsage();
    }

    void EnsureTemplateNameFree(string name, string? except)
    {
        if (_app.ListTemplates().Any(t => t.Id != except && CategoryNames.Same(t.Name, name)))
            throw new ClipperException(ErrorCodes.TemplateNameTaken, name, ClipperException.Arg("name", name));
    }

    TemplateDetailDto Detail(TemplateRow template) => new(Summary(template, TemplateUsage()), template.Categories);

    static TemplateSummaryDto Summary(TemplateRow template, IReadOnlyDictionary<string, int> usage) =>
        new(template.Id, template.Name, template.BuiltIn, template.Categories.Count, template.BasedOn,
            usage.GetValueOrDefault(template.Id), template.BuiltInPending);

    /// <summary>How many projects of the library use each template. An unavailable library counts
    /// as no projects. The answer is kept until a project or the library changes, or the project
    /// list is read again, so editing a template does not scan every project on each keystroke.</summary>
    IReadOnlyDictionary<string, int> TemplateUsage()
    {
        if (_usage is { } cached) return cached;
        var root = ConfiguredRoot();
        if (root is null || !Directory.Exists(root)) return new Dictionary<string, int>();
        try
        {
            return RememberUsage(Scan(root));
        }
        catch (ClipperException)
        {
            return new Dictionary<string, int>();
        }
    }

    IReadOnlyDictionary<string, int>? _usage;

    IReadOnlyDictionary<string, int> RememberUsage(IEnumerable<ScannedProject> projects) =>
        _usage = projects.Where(p => p.Record?.Template is not null)
            .GroupBy(p => p.Record!.Template!.TemplateId)
            .ToDictionary(g => g.Key, g => g.Count());
}
