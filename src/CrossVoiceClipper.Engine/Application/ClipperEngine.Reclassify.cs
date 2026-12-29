using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>Reclassification (slice S7, D22, D70, D83; Technical Architecture §13): pending clips classified with
/// another model, or with an older text of their category, are classified again on request, keeping their edges and
/// character. The extraction worker runs it when no file is due.</summary>
public sealed partial class ClipperEngine
{
    const string ReclassifyKey = "reclassify";
    const string ReclassifyRequested = "requested";

    /// <summary>The running reclassification's progress; guarded by <see cref="_extractSync"/>.</summary>
    (Guid ProjectId, int Done, int Total)? _reclassify;

    /// <summary>The hash of each active speech category's text now, as clips store it at classification.</summary>
    static Dictionary<string, string> CategoryHashes(IReadOnlyList<CategoryDto> speech) =>
        speech.Select(c => (c.Id, Text: ExtractionRules.ClassificationText(c))).Where(x => x.Text is not null)
            .ToDictionary(x => x.Id, x => ExtractionRules.TextHash(x.Text!));

    /// <summary>Whether a clip can be reclassified: pending, not reviewed, speech, and classified with another model or
    /// an older text of its category (D22, D70, D83).</summary>
    static bool IsDue(ClipRecord c, string? activeModel, IReadOnlyDictionary<string, string> hashes) =>
        c.Kind == ClipKind.Speech && c.State == ClipState.Pending && !c.Reviewed
        && ((activeModel is not null && c.Model != activeModel)
            || (c.CategoryId is { } category && c.CategoryHash is { } stored && hashes.TryGetValue(category, out var now) && now != stored));

    /// <summary>The active language model's name, or null when none is active.</summary>
    string? ActiveModelOrNull()
    {
        try { return string.IsNullOrEmpty(ActiveLlmId()) ? null : ActiveLlmName(); }
        catch (ClipperException) { return null; }
    }

    /// <summary>«Reclasificar» (D22): asks the worker to classify the project's due clips again.</summary>
    public ClipLibraryDto RequestReclassify(Guid projectId)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            ProjectStore.WriteSetting(folder, ReclassifyKey, ReclassifyRequested);
            Log(DiagnosticLevels.Info, EventCodes.ReclassifyRequested, ClipperException.Arg("project", projectId.ToString("D")));
        }
        KickExtraction();
        return GetClips(projectId);
    }

    /// <summary>Runs a requested reclassification of the open project when its queue is not paused. Returns whether
    /// it did any work, so the worker looks again.</summary>
    async Task<bool> ReclassifyAsync()
    {
        Guid? open;
        lock (_acquisitionSync) open = _openProject;
        if (open is not { } projectId) return false;
        string folder;
        List<ClipRecord> due;
        List<ClassifyUnit> units;
        List<CategoryDto> speech;
        Dictionary<string, string> hashes;
        string model;
        try
        {
            lock (_sync)
            {
                folder = ProjectFolder(projectId);
                if (ProjectStore.ReadSetting(folder, ReclassifyKey) != ReclassifyRequested) return false;
                if (ReadRun(folder) == ExtractionRun.Paused) return false;
                var project = Readable(Find(RequireRoot(), projectId));
                var active = ActiveModelOrNull();
                (_, var speechCategories) = ActiveCategories(project);
                speech = speechCategories.ToList();
                hashes = CategoryHashes(speech);
                due = ProjectStore.ReadClips(folder).Where(c => IsDue(c, active, hashes)).OrderBy(c => c.ItemId).ThenBy(c => c.StartMs).ToList();
                if (due.Count == 0 || active is null || speech.Count == 0)
                {
                    ProjectStore.WriteSetting(folder, ReclassifyKey, null);
                    RaiseClips(projectId, ClipSelection.None());
                    return false;
                }
                model = active;
                units = [];
                foreach (var group in due.GroupBy(c => c.ItemId))
                {
                    var phrases = ProjectStore.ReadPhraseWords(folder, group.Key)
                        .Select(p => (Start: p.Value.Min(w => w.StartMs), End: p.Value.Max(w => w.EndMs), Words: p.Value))
                        .Where(p => p.Words.Count > 0).OrderBy(p => p.Start).ToList();
                    foreach (var clip in group)
                    {
                        var inside = phrases.SelectMany(p => p.Words).Where(w => (w.StartMs + w.EndMs) / 2 >= clip.StartMs && (w.StartMs + w.EndMs) / 2 <= clip.EndMs)
                            .OrderBy(w => w.StartMs).Select(w => w.Text.Trim()).Where(w => w.Length > 0).ToList();
                        if (inside.Count == 0) inside = clip.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
                        var previous = phrases.LastOrDefault(p => p.End <= clip.StartMs).Words;
                        var following = phrases.FirstOrDefault(p => p.Start >= clip.EndMs).Words;
                        units.Add(new ClassifyUnit(clip.Id, inside, previous is null ? null : string.Concat(previous.Select(w => w.Text)).Trim(),
                            following is null ? null : string.Concat(following.Select(w => w.Text)).Trim()));
                    }
                }
            }
        }
        catch (ClipperException)
        {
            return false;
        }

        using var stop = new CancellationTokenSource();
        lock (_extractSync)
        {
            _extractJob = stop;
            _extractProject = projectId;
            _reclassify = (projectId, 0, due.Count);
        }
        RaiseClips(projectId, ClipSelection.None());
        var changed = 0;
        try
        {
            var categories = new List<ClassifyCategory>();
            foreach (var c in speech)
            {
                var text = ExtractionRules.ClassificationText(c)!;
                if (!c.Texts.ContainsKey(Languages.English) || string.IsNullOrWhiteSpace(c.Texts[Languages.English].Definition))
                    text = await EnglishTextAsync(text, stop.Token).ConfigureAwait(false);
                categories.Add(new ClassifyCategory(c.Id, text));
            }
            for (int at = 0, taken; at < units.Count; at += taken)
            {
                var chunk = units.Skip(at).Take(ClassifyChunkNow).ToList();
                taken = chunk.Count;
                var matches = await _classifier.ClassifyAsync(chunk, categories, _ => { }, _ => { }, stop.Token).ConfigureAwait(false);
                var updates = new List<(ClipRecord Read, ClipRecord Now)>();
                foreach (var match in matches)
                {
                    var clip = due.FirstOrDefault(c => c.Id == match.UnitId);
                    if (clip is null) continue;
                    updates.Add((clip, Reclassified(clip, match, model, hashes)));
                }
                lock (_sync) changed += ProjectStore.SaveReclassified(ProjectFolder(projectId), updates);
                lock (_extractSync) _reclassify = (projectId, Math.Min(due.Count, at + chunk.Count), due.Count);
                RaiseClips(projectId, ClipSelection.Of(updates.Select(u => u.Now.Id)));
            }
            lock (_sync) ProjectStore.WriteSetting(ProjectFolder(projectId), ReclassifyKey, null);
            SafeLog(DiagnosticLevels.Info, EventCodes.ReclassifyDone, new Dictionary<string, string>
            {
                ["project"] = projectId.ToString("D"), ["due"] = due.Count.ToString(CultureInfo.InvariantCulture),
                ["changed"] = changed.ToString(CultureInfo.InvariantCulture),
            });
        }
        catch (Exception) when (stop.IsCancellationRequested)
        {
            // Paused, another model or card, or the project closed: what was stored stays, the rest is asked again later.
        }
        catch (Exception ex) when (ex is ClipperException or IOException or HttpRequestException)
        {
            // A failure ends the request: the notice offers «Reclasificar» again instead of retrying for ever.
            SafeLog(DiagnosticLevels.Error, ex is ClipperException typed ? typed.Code : ErrorCodes.Unexpected, null, ex.ToString());
            try { lock (_sync) ProjectStore.WriteSetting(ProjectFolder(projectId), ReclassifyKey, null); }
            catch (ClipperException) { }
        }
        finally
        {
            lock (_extractSync)
            {
                _extractJob = null;
                _extractProject = null;
                _reclassify = null;
            }
            RaiseClips(projectId, ClipSelection.None());
        }
        return true;
    }

    /// <summary>A clip as reclassification leaves it: the category reasons follow the new answer, the others stay, and
    /// it publishes when none is left (D112 point 12).</summary>
    static ClipRecord Reclassified(ClipRecord clip, ClassifyMatch match, string model, IReadOnlyDictionary<string, string> hashes)
    {
        var reasons = clip.Reasons.Where(r => r is not ClipReasons.Category and not ClipReasons.Uncategorized).ToList();
        string? category = null;
        if (match.Failed || match.CategoryId is null) reasons.Add(ClipReasons.Uncategorized);
        else
        {
            category = match.CategoryId;
            if (!match.Verified) reasons.Add(ClipReasons.Category);
        }
        reasons = reasons.OrderBy(r => ClipReasons.All.ToList().IndexOf(r)).ToList();
        return clip with
        {
            CategoryId = category,
            CategoryHash = category is null ? null : hashes.GetValueOrDefault(category),
            Reasons = reasons,
            State = reasons.Count == 0 ? ClipState.Published : ClipState.Pending,
            Model = model,
            ModelReason = Reason(match.Reason),
            CheckReason = Reason(match.CheckReason),
        };
    }
}
