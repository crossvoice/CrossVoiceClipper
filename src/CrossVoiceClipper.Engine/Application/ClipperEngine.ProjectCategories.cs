using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Categories;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>Slice S2: each project's template, which it follows as it is now (D83), its category
/// switches (D36), its audio override (D14), and the global processing defaults (D14, D15, D19).</summary>
public sealed partial class ClipperEngine
{
    public ProjectCategoriesDto GetProjectCategories(Guid id)
    {
        lock (_sync) return Categories(Readable(Find(RequireRoot(), id)));
    }

    /// <summary>Makes the project use a template: a project from before S2 or whose template was
    /// deleted chooses one, and any project can change to another (D82, D83). Its switches start
    /// over, so all the new template's categories are on. Choosing the template it already uses
    /// changes nothing.</summary>
    public ProjectCategoriesDto SetProjectTemplate(Guid id, string templateId)
    {
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), id));
            var current = project.Record!.Template;
            var template = UsableTemplate(templateId);
            if (current?.TemplateId == template.Id) return Categories(project);
            ProjectStore.SetTemplate(project.Folder, new ProjectTemplateLink(template.Id, template.Name, new Dictionary<string, bool>()), _time.GetUtcNow());
            _app.Set((AppStore.KeyLastTemplate, template.Id));
            if (current is null)
                Log(DiagnosticLevels.Info, EventCodes.ProjectTemplateChosen,
                    new Dictionary<string, string> { ["name"] = project.Record.Name, ["template"] = template.Name });
            else
                Log(DiagnosticLevels.Info, EventCodes.ProjectTemplateChanged, new Dictionary<string, string>
                {
                    ["name"] = project.Record.Name,
                    ["from"] = _app.GetTemplate(current.TemplateId)?.Name ?? current.TemplateName,
                    ["to"] = template.Name,
                });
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
            var (link, template) = RequireLiveTemplate(project);
            if (template.Categories.All(c => c.Id != categoryId)) throw new ClipperException(ErrorCodes.CategoryNotFound, categoryId);
            var on = ProjectSwitches.Enabled(template.Categories, link.Switches);
            if (!enabled && on.Contains(categoryId) && on.Count == 1)
                throw new ClipperException(ErrorCodes.ProjectLastCategory, categoryId, ClipperException.Arg("name", project.Record!.Name));
            // Stored switches that turn every category off no longer count: all are on (D83).
            ProjectStore.SetSwitches(project.Folder, new Dictionary<string, bool> { [categoryId] = enabled },
                startOver: ProjectSwitches.AllOff(template.Categories, link.Switches));
            Raise(HostEventKinds.ProjectsChanged);
            return Categories(Reread(project));
        }
    }

    public ProjectCategoriesDto EnableAllCategories(Guid id)
    {
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), id));
            RequireLiveTemplate(project);
            ProjectStore.SetSwitches(project.Folder, new Dictionary<string, bool>(), startOver: true);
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

    /// <summary>D251: the project's «Igualar el volumen de los clips»; null follows Ajustes (as noise reduction, D14). The Library hears
    /// the change at once and the next export writes the files again.</summary>
    public ProjectCategoriesDto SetProjectLevel(Guid id, bool? level)
    {
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), id));
            ProjectStore.WriteSetting(project.Folder, LevelKey, level is bool on ? (on ? "true" : "false") : null);
            Raise(HostEventKinds.ProjectsChanged);
            return Categories(Reread(project));
        }
    }

    /// <summary>N2: the project's automatic composition; null follows Ajustes (D212, as noise reduction, D14).</summary>
    public ProjectCategoriesDto SetProjectComposition(Guid id, bool? composition)
    {
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), id));
            ProjectStore.WriteSetting(project.Folder, CompositionKey, composition is bool on ? (on ? "true" : "false") : null);
            Raise(HostEventKinds.ProjectsChanged);
            RaiseExtraction(id);
        }
        KickExtraction();
        lock (_sync) return Categories(Reread(Readable(Find(RequireRoot(), id))));
    }

    /// <summary>N2: the composer's first-use notice was seen (audit §4); it is shown once.</summary>
    public ProcessingSettingsDto DismissComposerNotice()
    {
        lock (_sync)
        {
            _app.Set((AppStore.KeyComposerNotice, "true"));
            Raise(HostEventKinds.SettingsChanged);
            return ReadProcessing();
        }
    }

    // ------------------------------------------------------------------ processing settings

    public ProcessingSettingsDto GetProcessingSettings()
    {
        lock (_sync) return ReadProcessing();
    }

    public ProcessingSettingsDto SetProcessingSettings(ProcessingSettingsDto value)
    {
        var echoWasOn = RemoveEchoOn();
        var stored = StoreProcessingSettings(value);
        if (value.RemoveEcho && !echoWasOn) FetchEchoModel();
        if (!value.RemoveEcho && echoWasOn) LeaveEchoModel();
        // The Models page lists the option's model only while it is on.
        if (value.RemoveEcho != echoWasOn) RaiseModelsChanged();
        return stored;
    }

    ProcessingSettingsDto StoreProcessingSettings(ProcessingSettingsDto value)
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
            Range(value.CompositionPerCategory >= ProcessingLimits.CompositionPerCategoryLow, "composed lines per category");
            var invariant = CultureInfo.InvariantCulture;
            _app.Set(
                (AppStore.KeyNoiseReduction, value.NoiseReduction ? "true" : "false"),
                (AppStore.KeyLevelVolume, value.LevelVolume ? "true" : "false"),
                (AppStore.KeyEvenTone, value.EvenTone ? "true" : "false"),
                (AppStore.KeyRemoveEcho, value.RemoveEcho ? "true" : "false"),
                (AppStore.KeyVoiceMinSimilarity, Math.Round(value.VoiceMinSimilarity, 2).ToString("0.00", invariant)),
                (AppStore.KeyVoiceMargin, Math.Round(value.VoiceMargin, 2).ToString("0.00", invariant)),
                (AppStore.KeyClipMaxSeconds, value.ClipMaxSeconds.ToString(invariant)),
                (AppStore.KeyComposition, value.Composition ? "true" : "false"),
                (AppStore.KeyCompositionPerCategory, value.CompositionPerCategory.ToString(invariant)));
            Log(DiagnosticLevels.Info, EventCodes.ProcessingSettingsChanged);
            Raise(HostEventKinds.SettingsChanged);
            // A character that follows Settings is recognized with the new values (D15).
            InvalidateRecognition();
            RaiseOpenVoices();
            // N2: composition turned on starts the pass of the open project's running queue.
            KickExtraction();
            return ReadProcessing();
        }
    }

    /// <summary>D88: voice strictness values saved under the S2 scale move to the step in the same place
    /// of the new scale; a custom value moves to the step of the nearest former one. Nothing recognized
    /// voices before S4, so no result changes. Runs once.</summary>
    void MigrateVoiceScale()
    {
        if (_app.Get(AppStore.KeyVoiceScale) == "2") return;
        var invariant = CultureInfo.InvariantCulture;
        var changes = new List<(string, string)> { (AppStore.KeyVoiceScale, "2") };
        if (double.TryParse(_app.Get(AppStore.KeyVoiceMinSimilarity), NumberStyles.Float, invariant, out var similarity))
        {
            var index = VoiceStrictness.FormerSteps.Select((s, i) => (s, i)).OrderBy(x => Math.Abs(x.s.MinSimilarity - similarity)).First().i;
            var step = VoiceStrictness.Steps[index];
            changes.Add((AppStore.KeyVoiceMinSimilarity, step.MinSimilarity.ToString("0.00", invariant)));
            changes.Add((AppStore.KeyVoiceMargin, step.Margin.ToString("0.00", invariant)));
        }
        _app.Set([.. changes]);
    }

    ProcessingSettingsDto ReadProcessing()
    {
        var invariant = CultureInfo.InvariantCulture;
        var defaults = ProcessingLimits.Defaults;
        return new ProcessingSettingsDto(
            _app.Get(AppStore.KeyNoiseReduction) is { } noise ? noise == "true" : defaults.NoiseReduction,
            double.TryParse(_app.Get(AppStore.KeyVoiceMinSimilarity), NumberStyles.Float, invariant, out var similarity) ? similarity : defaults.VoiceMinSimilarity,
            double.TryParse(_app.Get(AppStore.KeyVoiceMargin), NumberStyles.Float, invariant, out var margin) ? margin : defaults.VoiceMargin,
            int.TryParse(_app.Get(AppStore.KeyClipMaxSeconds), NumberStyles.Integer, invariant, out var seconds) ? seconds : defaults.ClipMaxSeconds,
            _app.Get(AppStore.KeyComposition) is { } composition ? composition == "true" : ProcessingLimits.DefaultComposition,
            _app.Get(AppStore.KeyComposerNotice) == "true",
            int.TryParse(_app.Get(AppStore.KeyCompositionPerCategory), NumberStyles.Integer, invariant, out var perCategory)
                ? Math.Max(ProcessingLimits.CompositionPerCategoryLow, perCategory) : ProcessingLimits.DefaultCompositionPerCategory,
            _app.Get(AppStore.KeyLevelVolume) is { } level ? level == "true" : ProcessingLimits.DefaultLevelVolume,
            EvenToneOn(), RemoveEchoOn());
    }

    /// <summary>The template proposed for the next project: the last one used, while it still
    /// exists and has categories, otherwise Game communication.</summary>
    public string SuggestedTemplateId()
    {
        lock (_sync)
        {
            var last = _app.Get(AppStore.KeyLastTemplate);
            return last is not null && _app.GetTemplate(last) is { Categories.Count: > 0 } ? last : BuiltInTemplates.GameCommunication;
        }
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>A template a project can use: one that exists and has categories.</summary>
    TemplateRow UsableTemplate(string templateId)
    {
        var template = RequireTemplate(templateId);
        if (template.Categories.Count == 0) throw new ClipperException(ErrorCodes.TemplateEmpty, template.Id, ClipperException.Arg("name", template.Name));
        return template;
    }

    /// <summary>The project's template as it is now; a project without one, or whose template was
    /// deleted, chooses one first (D83).</summary>
    (ProjectTemplateLink Link, TemplateRow Template) RequireLiveTemplate(ScannedProject project)
    {
        var link = project.Record!.Template
            ?? throw new ClipperException(ErrorCodes.ProjectTemplateMissing, project.Folder, ClipperException.Arg("name", project.Record.Name));
        var template = _app.GetTemplate(link.TemplateId)
            ?? throw new ClipperException(ErrorCodes.ProjectTemplateMissing, link.TemplateId, ClipperException.Arg("name", project.Record.Name));
        return (link, template);
    }

    static ScannedProject Reread(ScannedProject project) => project with { Record = ProjectStore.Read(project.Folder) };

    ProjectCategoriesDto Categories(ScannedProject project)
    {
        var link = project.Record!.Template;
        var template = link is null ? null : _app.GetTemplate(link.TemplateId);
        var items = new List<ProjectCategoryDto>();
        if (link is not null && template is not null)
        {
            var on = ProjectSwitches.Enabled(template.Categories, link.Switches);
            items.AddRange(template.Categories.Select(c => new ProjectCategoryDto(c, on.Contains(c.Id))));
        }
        return new ProjectCategoriesDto(project.Id, TemplateInfo(link, template), items,
            ProjectStore.ReadNoiseReduction(project.Folder), ReadProcessing().NoiseReduction,
            CompositionOverride(project.Folder), ReadProcessing().Composition,
            LevelOverride(project.Folder), ReadProcessing().LevelVolume);
    }

    /// <summary>Every template, by id, for a list of projects.</summary>
    IReadOnlyDictionary<string, TemplateRow> TemplatesById() => _app.ListTemplates().ToDictionary(t => t.Id);

    static ProjectTemplateDto? TemplateInfo(ProjectTemplateLink? link, TemplateRow? template)
    {
        if (link is null) return null;
        if (template is null) return new ProjectTemplateDto(link.TemplateId, link.TemplateName, true, 0, 0);
        return new ProjectTemplateDto(template.Id, template.Name, false, template.Categories.Count,
            ProjectSwitches.Enabled(template.Categories, link.Switches).Count);
    }
}
