using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.FileSystem;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

public sealed partial class ClipperEngine
{
    public IReadOnlyList<ProjectDto> ListProjects()
    {
        lock (_sync)
        {
            var templates = TemplatesById();
            var scanned = Scan(RequireRoot());
            RememberUsage(scanned);
            // M8: kept for the assistant, which names the largest ones without measuring every folder again.
            _projectsSeen = scanned.Select(p => ToDto(p, templates)).ToList();
            return _projectsSeen;
        }
    }

    public ProjectDto GetProject(Guid id)
    {
        lock (_sync) return ToDto(Find(RequireRoot(), id));
    }

    /// <summary>Creates an empty project in its own subfolder (screen 13 A) that uses the chosen
    /// template, all its categories on (screen 32 B, D83). Without a template, the project chooses
    /// one later, as a project from before S2 does.</summary>
    public ProjectDto CreateProject(string requestedName, string? templateId = null)
    {
        lock (_sync)
        {
            var name = ProjectName.Validate(requestedName);
            var chosen = templateId is null ? null : UsableTemplate(templateId);
            var template = chosen is null ? null : new ProjectTemplateLink(chosen.Id, chosen.Name, new Dictionary<string, bool>());
            var root = RequireRoot();
            var folderName = ProjectName.ToFolderName(name);
            EnsureUnique(Scan(root), name, folderName, except: null);
            var folder = Path.Combine(root, folderName);
            if (Directory.Exists(folder))
                throw new ClipperException(ErrorCodes.ProjectFolderExists, folder, ClipperException.Arg("folder", folderName));
            var record = new ProjectRecord(Guid.NewGuid(), name, _time.GetUtcNow(), null, template);
            try
            {
                Directory.CreateDirectory(folder);
                ProjectStore.Create(folder, record);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ClipperException)
            {
                Folders.TryDelete(folder);
                if (ex is ClipperException typed) throw typed;
                throw new ClipperException(ErrorCodes.ProjectCreateFailed, ex.Message, ClipperException.Arg("name", name), ex);
            }
            if (templateId is not null) _app.Set((AppStore.KeyLastTemplate, templateId));
            Log(DiagnosticLevels.Info, EventCodes.ProjectCreated, ClipperException.Arg("name", name));
            Raise(HostEventKinds.ProjectsChanged);
            if (templateId is not null) Raise(HostEventKinds.TemplatesChanged);
            return ToDto(new ScannedProject(folder, record, null));
        }
    }

    /// <summary>Opens a project: it becomes the one whose sources are acquired and watched (S3).</summary>
    public ProjectDto OpenProject(Guid id)
    {
        ProjectDto dto;
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), id));
            ProjectStore.UpdateOpened(project.Folder, _time.GetUtcNow());
            // S9: what the project leaves behind goes before its workers start (D127, §15).
            TidyProject(project.Folder);
            // Switches that turn every category of its template off no longer count: stored as all
            // on, for a project that could not be written when its template changed, or whose copy
            // of a template version differed from the template it now follows (D83).
            if (project.Record!.Template is { } link && _app.GetTemplate(link.TemplateId) is { } template
                && ProjectSwitches.AllOff(template.Categories, link.Switches))
                ProjectStore.TidySwitches(project.Folder, template.Categories.Select(c => c.Id).ToHashSet(), startOver: true);
            Log(DiagnosticLevels.Info, EventCodes.ProjectOpened, ClipperException.Arg("name", project.Record!.Name));
            Raise(HostEventKinds.ProjectsChanged);
            dto = ToDto(project with { Record = ProjectStore.Read(project.Folder) });
        }
        SetOpenProject(id);
        return dto;
    }

    /// <summary>Renames a project and its subfolder (D58). If Windows blocks the folder rename,
    /// for example because a file inside is open, nothing changes.</summary>
    public ProjectDto RenameProject(Guid id, string requestedName)
    {
        lock (_sync)
        {
            var name = ProjectName.Validate(requestedName);
            var root = RequireRoot();
            var scanned = Scan(root);
            var project = Readable(Find(scanned, id));
            var oldName = project.Record!.Name;
            if (string.Equals(oldName, name, StringComparison.Ordinal)) return ToDto(project);
            var folderName = ProjectName.ToFolderName(name);
            EnsureUnique(scanned, name, folderName, except: id);
            var oldFolder = project.Folder;
            var newFolder = Path.Combine(root, folderName);
            var folderChanges = !string.Equals(project.FolderName, folderName, StringComparison.Ordinal);
            if (folderChanges)
            {
                if (Directory.Exists(newFolder) && !ProjectName.SameName(project.FolderName, folderName))
                    throw new ClipperException(ErrorCodes.ProjectFolderExists, newFolder, ClipperException.Arg("folder", folderName));
                WaitForDecodes();
                try
                {
                    MoveFolder(oldFolder, newFolder);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    throw new ClipperException(ErrorCodes.ProjectRenameBlocked, $"{oldFolder}: {ex.Message}", ClipperException.Arg("name", oldName), ex);
                }
            }
            var current = folderChanges ? newFolder : oldFolder;
            try
            {
                ProjectStore.UpdateName(current, name);
            }
            catch (Exception failure)
            {
                // The name could not be stored: put the folder back, so nothing changes (D58).
                if (folderChanges)
                {
                    try { MoveFolder(newFolder, oldFolder); }
                    catch (Exception undo) when (undo is IOException or UnauthorizedAccessException)
                    {
                        Log(DiagnosticLevels.Error, EventCodes.ProjectRenameIncomplete,
                            new Dictionary<string, string> { ["name"] = oldName, ["folder"] = newFolder }, undo.Message);
                    }
                }
                if (failure is ClipperException) throw;
                throw new ClipperException(ErrorCodes.StorageFailed, failure.Message, inner: failure);
            }
            Log(DiagnosticLevels.Info, EventCodes.ProjectRenamed, new Dictionary<string, string> { ["from"] = oldName, ["to"] = name });
            Raise(HostEventKinds.ProjectsChanged);
            return ToDto(new ScannedProject(current, ProjectStore.Read(current), null));
        }
    }

    /// <summary>S9: project folders the shell refused to recycle in this run, because Windows would have deleted them
    /// permanently; their delete asks for the explicit permanent delete (D58).</summary>
    readonly HashSet<string> _recycleRefused = new(StringComparer.OrdinalIgnoreCase);

    public DeleteCheckDto CheckDelete(Guid id)
    {
        lock (_sync)
        {
            var project = Find(RequireRoot(), id);
            var size = Folders.Measure(project.Folder);
            var capacity = _recycleBin.Check(project.Folder, size.Bytes);
            // S9: a folder the shell refused to recycle (Windows would have deleted it permanently) is told as such.
            if (capacity.Fits && _recycleRefused.Contains(project.Folder))
                capacity = new RecycleCapacity(false, ErrorCodes.RecycleBinUnavailable, capacity.CapacityBytes);
            return new DeleteCheckDto(id, size.Bytes, size.Files, capacity.Fits, capacity.ReasonCode);
        }
    }

    /// <summary>Deletes a project (screen 14 A, D58): its subfolder goes to the Recycle Bin.
    /// When the folder cannot go there, the call fails with the reason, and only an explicit
    /// <paramref name="permanent"/> request deletes it for good.</summary>
    public void DeleteProject(Guid id, bool permanent)
    {
        // M2: an open project stops its work first, so its files are not in use (D248).
        CloseBeforeDelete(id);
        lock (_sync)
        {
            var project = Find(RequireRoot(), id);
            var name = project.Record?.Name ?? project.FolderName;
            WaitForDecodes();
            if (!permanent)
            {
                var capacity = _recycleBin.Check(project.Folder, Folders.Measure(project.Folder).Bytes);
                if (!capacity.Fits || _recycleRefused.Contains(project.Folder))
                    throw new ClipperException(capacity.ReasonCode ?? ErrorCodes.RecycleBinUnavailable, project.Folder, ClipperException.Arg("name", name));
                try
                {
                    _recycleBin.Recycle(project.Folder);
                }
                catch (ClipperException ex) when (ex.Code == ErrorCodes.RecycleBinUnavailable)
                {
                    // S9: the shell would have deleted it permanently and refused instead; the dialog offers that explicitly.
                    _recycleRefused.Add(project.Folder);
                    throw new ClipperException(ErrorCodes.RecycleBinUnavailable, ex.Detail, ClipperException.Arg("name", name), ex);
                }
                catch (ClipperException ex) when (!ex.Args.ContainsKey("name"))
                {
                    throw new ClipperException(ex.Code, ex.Detail, ClipperException.Arg("name", name), ex);
                }
                Log(DiagnosticLevels.Info, EventCodes.ProjectRecycled, ClipperException.Arg("name", name));
            }
            else
            {
                // Move the folder aside first: that fails as a whole if anything inside is
                // open, so a blocked delete leaves the project untouched instead of half gone.
                var doomed = project.Folder + DeletingMarker + Guid.NewGuid().ToString("N")[..8];
                try
                {
                    Directory.Move(project.Folder, doomed);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    throw new ClipperException(ErrorCodes.ProjectDeleteBlocked, $"{project.Folder}: {ex.Message}", ClipperException.Arg("name", name), ex);
                }
                try
                {
                    Directory.Delete(doomed, recursive: true);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Log(DiagnosticLevels.Warning, EventCodes.ProjectLeftover, ClipperException.Arg("path", doomed), ex.Message);
                }
                Log(DiagnosticLevels.Warning, EventCodes.ProjectDeletedPermanently, ClipperException.Arg("name", name));
            }
            Raise(HostEventKinds.ProjectsChanged);
        }
    }

    // ------------------------------------------------------------------ helpers

    static ScannedProject Find(string root, Guid id) => Find(Scan(root), id);

    static ScannedProject Find(IEnumerable<ScannedProject> projects, Guid id) =>
        projects.FirstOrDefault(p => p.Id == id)
        ?? throw new ClipperException(ErrorCodes.ProjectNotFound, id.ToString("D"));

    static ScannedProject Readable(ScannedProject project) =>
        project.Record is null
            ? throw new ClipperException(project.Problem ?? ErrorCodes.ProjectUnreadable, project.Folder, ClipperException.Arg("name", project.FolderName))
            : project;

    static void EnsureUnique(IEnumerable<ScannedProject> projects, string name, string folderName, Guid? except)
    {
        foreach (var other in projects)
        {
            if (except is not null && other.Id == except) continue;
            if ((other.Record is not null && ProjectName.SameName(other.Record.Name, name)) || ProjectName.SameName(other.FolderName, folderName))
                throw new ClipperException(ErrorCodes.ProjectNameTaken, other.Folder, ClipperException.Arg("name", name));
        }
    }

    /// <summary>Directory.Move, including a change of letter case only, which needs a step
    /// through a temporary name.</summary>
    static void MoveFolder(string from, string to)
    {
        if (ProjectName.SameName(Path.GetFileName(from), Path.GetFileName(to)) && Folders.SamePath(Path.GetDirectoryName(from)!, Path.GetDirectoryName(to)!))
        {
            var temporary = from + RenamingMarker + Guid.NewGuid().ToString("N")[..8];
            Directory.Move(from, temporary);
            try { Directory.Move(temporary, to); }
            catch
            {
                Directory.Move(temporary, from);
                throw;
            }
            return;
        }
        Directory.Move(from, to);
    }
}
