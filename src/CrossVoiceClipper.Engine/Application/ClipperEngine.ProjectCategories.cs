using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Categories;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>Slice S2: each project's copy of its template version, its category switches
/// (D36), its audio override (D14), the template update with its preview (D21), and the global
/// processing defaults (D14, D15, D19).</summary>
public sealed partial class ClipperEngine
{
    public ProjectCategoriesDto GetProjectCategories(Guid id)
    {
        lock (_sync) return Categories(Readable(Find(RequireRoot(), id)));
    }

    /// <summary>A project created before S2 chooses its template once (D70).</summary>
    public ProjectCategoriesDto ChooseProjectTemplate(Guid id, string templateId)
    {
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), id));
            if (project.Record!.Template is not null)
                throw new ClipperException(ErrorCodes.ProjectTemplateAssigned, project.Folder, ClipperException.Arg("name", project.Record.Name));
            var copy = CopyOf(templateId);
            ProjectStore.ReplaceTemplate(project.Folder, copy, _time.GetUtcNow());
            _app.Set((AppStore.KeyLastTemplate, templateId));
            Log(DiagnosticLevels.Info, EventCodes.ProjectTemplateChosen,
                new Dictionary<string, string> { ["name"] = project.Record.Name, ["template"] = copy.TemplateName });
            Raise(HostEventKinds.ProjectsChanged);
            Raise(HostEventKinds.TemplatesChanged);
            return Categories(Reread(project));
        }
    }

    /// <summary>Switches one category of the project on or off (D36). At least one stays on.</summary>
    public ProjectCategoriesDto SetCategoryEnabled(Guid id, string categoryId, bool enabled)
    {
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), id));
            var copy = RequireCopy(project);
            if (copy.Categories.All(c => c.Id != categoryId)) throw new ClipperException(ErrorCodes.CategoryNotFound, categoryId);
            if (!enabled && copy.IsEnabled(categoryId) && copy.EnabledCount == 1)
                throw new ClipperException(ErrorCodes.ProjectLastCategory, categoryId, ClipperException.Arg("name", project.Record!.Name));
            ProjectStore.SetSwitches(project.Folder, new Dictionary<string, bool> { [categoryId] = enabled });
            Raise(HostEventKinds.ProjectsChanged);
            return Categories(Reread(project));
        }
    }

    public ProjectCategoriesDto EnableAllCategories(Guid id)
    {
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), id));
            var copy = RequireCopy(project);
            ProjectStore.SetSwitches(project.Folder, copy.Categories.ToDictionary(c => c.Id, _ => true));
            Raise(HostEventKinds.ProjectsChanged);
            return Categories(Reread(project));
        }
    }

    /// <summary>The project's noise reduction: null follows the global setting (D14).</summary>
    public ProjectCategoriesDto SetProjectAudio(Guid id, bool? noiseReduction)
    {
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), id));
            ProjectStore.SetNoiseReduction(project.Folder, noiseReduction);
            Raise(HostEventKinds.ProjectsChanged);
            return Categories(Reread(project));
        }
    }

    /// <summary>What updating the project to its template's latest version changes (screen 34 B).</summary>
    public TemplateUpdatePreviewDto PreviewTemplateUpdate(Guid id)
    {
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), id));
            var (copy, template, latest) = UpdateTarget(project);
            var changes = TemplateContent.Diff(copy.Categories, latest.Categories, c => copy.IsEnabled(c));
            var unchanged = latest.Categories.Count(c => changes.All(x => x.CategoryId != c.Id));
            return new TemplateUpdatePreviewDto(id, template.Name, copy.Version, latest.Version, changes, unchanged);
        }
    }

    /// <summary>Updates the project to its template's latest version (D21): switches carry over,
    /// new categories are on only when listed in <see cref="TemplateUpdateRequest.Enable"/>, and
    /// switches of removed categories are dropped. At least one category stays on.</summary>
    public ProjectCategoriesDto ApplyTemplateUpdate(Guid id, TemplateUpdateRequest request)
    {
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), id));
            var (copy, template, latest) = UpdateTarget(project);
            // A version published after the preview: the user sees the new preview first.
            if (request.ToVersion != latest.Version)
                throw new ClipperException(ErrorCodes.ProjectUpdateStale, $"version {request.ToVersion} is not the latest ({latest.Version})",
                    ClipperException.Arg("name", template.Name));
            var enable = request.Enable ?? [];
            var old = copy.Categories.Select(c => c.Id).ToHashSet();
            var switches = new Dictionary<string, bool>();
            foreach (var category in latest.Categories.Where(c => !old.Contains(c.Id)))
                switches[category.Id] = enable.Contains(category.Id);
            var updated = new ProjectTemplateCopy(template.Id, template.Name, latest.Version, latest.Categories, switches);
            var kept = latest.Categories.Where(c => old.Contains(c.Id)).Count(c => copy.IsEnabled(c.Id));
            if (kept + switches.Count(s => s.Value) == 0)
                throw new ClipperException(ErrorCodes.ProjectLastCategory, project.Folder, ClipperException.Arg("name", project.Record!.Name));
            ProjectStore.ReplaceTemplate(project.Folder, updated, _time.GetUtcNow());
            Log(DiagnosticLevels.Info, EventCodes.ProjectTemplateUpdated, new Dictionary<string, string>
            {
                ["name"] = project.Record!.Name, ["template"] = template.Name,
                ["from"] = copy.Version.ToString(), ["to"] = latest.Version.ToString(),
            });
            Raise(HostEventKinds.ProjectsChanged);
            Raise(HostEventKinds.TemplatesChanged);
            return Categories(Reread(project));
        }
    }

    // ------------------------------------------------------------------ processing settings

    public ProcessingSettingsDto GetProcessingSettings()
    {
        lock (_sync) return ReadProcessing();
    }

    public ProcessingSettingsDto SetProcessingSettings(ProcessingSettingsDto value)
    {
        lock (_sync)
        {
            static void Range(bool ok, string what)
            {
                if (!ok) throw new ClipperException(ErrorCodes.SettingsOutOfRange, what);
            }
            Range(value.VoiceMinSimilarity is >= ProcessingLimits.MinSimilarityLow - 1e-9 and <= ProcessingLimits.MinSimilarityHigh + 1e-9, "voice minimum similarity");
            Range(value.VoiceMargin is >= ProcessingLimits.MarginLow - 1e-9 and <= ProcessingLimits.MarginHigh + 1e-9, "voice margin");
            Range(value.ClipMaxSeconds is >= ProcessingLimits.ClipSecondsLow and <= ProcessingLimits.ClipSecondsHigh, "clip duration");
            var invariant = CultureInfo.InvariantCulture;
            _app.Set(
                (AppStore.KeyNoiseReduction, value.NoiseReduction ? "true" : "false"),
                (AppStore.KeyVoiceMinSimilarity, Math.Round(value.VoiceMinSimilarity, 2).ToString("0.00", invariant)),
                (AppStore.KeyVoiceMargin, Math.Round(value.VoiceMargin, 2).ToString("0.00", invariant)),
                (AppStore.KeyClipMaxSeconds, value.ClipMaxSeconds.ToString(invariant)));
            Log(DiagnosticLevels.Info, EventCodes.ProcessingSettingsChanged);
            Raise(HostEventKinds.SettingsChanged);
            return ReadProcessing();
        }
    }

    ProcessingSettingsDto ReadProcessing()
    {
        var invariant = CultureInfo.InvariantCulture;
        var defaults = ProcessingLimits.Defaults;
        return new ProcessingSettingsDto(
            _app.Get(AppStore.KeyNoiseReduction) is { } noise ? noise == "true" : defaults.NoiseReduction,
            double.TryParse(_app.Get(AppStore.KeyVoiceMinSimilarity), NumberStyles.Float, invariant, out var similarity) ? similarity : defaults.VoiceMinSimilarity,
            double.TryParse(_app.Get(AppStore.KeyVoiceMargin), NumberStyles.Float, invariant, out var margin) ? margin : defaults.VoiceMargin,
            int.TryParse(_app.Get(AppStore.KeyClipMaxSeconds), NumberStyles.Integer, invariant, out var seconds) ? seconds : defaults.ClipMaxSeconds);
    }

    /// <summary>The template proposed for the next project: the last one used, while it still
    /// exists and is published, otherwise Game communication.</summary>
    public string SuggestedTemplateId()
    {
        lock (_sync)
        {
            var last = _app.Get(AppStore.KeyLastTemplate);
            return last is not null && _app.GetTemplate(last) is { LatestVersion: not null } ? last : BuiltInTemplates.GameCommunication;
        }
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>A fresh copy of a template's latest version, all categories on.</summary>
    ProjectTemplateCopy CopyOf(string templateId)
    {
        var template = RequireTemplate(templateId);
        var latest = _app.LatestVersion(template.Id)
            ?? throw new ClipperException(ErrorCodes.TemplateNotPublished, template.Id, ClipperException.Arg("name", template.Name));
        return new ProjectTemplateCopy(template.Id, template.Name, latest.Version, latest.Categories, new Dictionary<string, bool>());
    }

    static ProjectTemplateCopy RequireCopy(ScannedProject project) =>
        project.Record!.Template ?? throw new ClipperException(ErrorCodes.ProjectTemplateMissing, project.Folder, ClipperException.Arg("name", project.Record.Name));

    (ProjectTemplateCopy Copy, TemplateRow Template, (int Version, IReadOnlyList<CategoryDto> Categories) Latest) UpdateTarget(ScannedProject project)
    {
        var copy = RequireCopy(project);
        var template = _app.GetTemplate(copy.TemplateId)
            ?? throw new ClipperException(ErrorCodes.ProjectTemplateMissing, copy.TemplateId, ClipperException.Arg("name", copy.TemplateName));
        var latest = _app.LatestVersion(template.Id);
        if (latest is not { } current || current.Version <= copy.Version)
            throw new ClipperException(ErrorCodes.ProjectUpToDate, template.Id, ClipperException.Arg("name", template.Name));
        return (copy, template, current);
    }

    static ScannedProject Reread(ScannedProject project) => project with { Record = ProjectStore.Read(project.Folder) };

    ProjectCategoriesDto Categories(ScannedProject project)
    {
        var copy = project.Record!.Template;
        var items = copy?.Categories.Select(c => new ProjectCategoryDto(c, copy.IsEnabled(c.Id))).ToList() ?? [];
        return new ProjectCategoriesDto(project.Id, TemplateInfo(copy, LatestVersions()), items,
            ProjectStore.ReadNoiseReduction(project.Folder), ReadProcessing().NoiseReduction);
    }

    /// <summary>The newest published version of every template that exists.</summary>
    IReadOnlyDictionary<string, (string Name, int? Latest)> LatestVersions() =>
        _app.ListTemplates().ToDictionary(t => t.Id, t => (t.Name, t.LatestVersion));

    static ProjectTemplateDto? TemplateInfo(ProjectTemplateCopy? copy, IReadOnlyDictionary<string, (string Name, int? Latest)> templates)
    {
        if (copy is null) return null;
        var exists = templates.TryGetValue(copy.TemplateId, out var current);
        return new ProjectTemplateDto(exists ? copy.TemplateId : null, exists ? current.Name : copy.TemplateName, copy.Version,
            exists ? current.Latest : null, copy.Categories.Count, copy.EnabledCount);
    }
}
