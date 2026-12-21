using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>Slice L3.2: what the web client needs beyond the Desktop's calls. The tabs that show a project (D156): the tab that
/// opens a project takes the work, closing a tab stops nothing (D144), and a tab that goes back to Projects lets its project stop
/// only when no other tab shows it, when the most recent of the projects other tabs show takes the work. And the files a browser
/// drops, which come without a path (D157): each is uploaded into the project's «uploads» folder, added from there as a file
/// source, and deleted once its audio copy is made (D76).</summary>
public sealed partial class ClipperEngine
{
    const string UploadsFolder = "uploads";
    /// <summary>An upload that no source names is kept this long, for the «Pista de audio» step that adds it after its upload.</summary>
    static readonly TimeSpan UnclaimedUploadKept = TimeSpan.FromDays(1);

    /// <summary>Which project each web tab shows, and when it last took the work (guarded by <see cref="_acquisitionSync"/>).</summary>
    readonly Dictionary<string, (Guid Project, long Took)> _tabs = new(StringComparer.Ordinal);
    /// <summary>The event streams each tab holds: a reconnecting tab opens its new stream before its old one is seen to end (review
    /// of L3.2), so a tab is forgotten only when its last stream ends.</summary>
    readonly Dictionary<string, int> _tabStreams = new(StringComparer.Ordinal);
    long _tabClock;
    /// <summary>Upload folders being written, never swept.</summary>
    readonly HashSet<string> _uploading = new(StringComparer.OrdinalIgnoreCase);

    // ------------------------------------------------------------------ tabs (D156)

    /// <summary>The project the Engine has open, the one whose sources are acquired and prepared.</summary>
    public OpenProjectDto GetOpenProject()
    {
        Guid? open;
        lock (_acquisitionSync) open = _openProject;
        if (open is not { } id) return new OpenProjectDto(null, null);
        lock (_sync)
        {
            try { return new OpenProjectDto(id, Find(RequireRoot(), id).Record?.Name); }
            catch (ClipperException) { return new OpenProjectDto(id, null); }
        }
    }

    /// <summary>A tab opens a project, or takes the work back with «Trabajar aquí»: it becomes the open project.</summary>
    public ProjectDto OpenProjectInTab(Guid id, string tab)
    {
        bool already;
        lock (_acquisitionSync) already = _openProject == id;
        // The project already working (a second tab on it, «Trabajar aquí» raced): recorded, and the open's sweeps do not run
        // while its own workers do (review of L3.2).
        var dto = already ? GetProject(id) : OpenProject(id);
        lock (_acquisitionSync) _tabs[tab] = (id, ++_tabClock);
        return dto;
    }

    /// <summary>A tab shows a project without taking the work: after it reconnects, so the project it shows is known again.</summary>
    public void ShowProjectInTab(Guid id, string tab)
    {
        lock (_sync) ProjectFolder(id);
        lock (_acquisitionSync)
            _tabs[tab] = (id, _tabs.TryGetValue(tab, out var shown) && shown.Project == id ? shown.Took : 0);
    }

    /// <summary>A tab leaves its project for Projects. The project stops only when it is the open one and no other tab shows it;
    /// then the project another tab took most recently goes on, if any.</summary>
    public void CloseProjectInTab(Guid id, string tab)
    {
        Guid? next;
        lock (_acquisitionSync)
        {
            _tabs.Remove(tab);
            if (_openProject != id || _tabs.Values.Any(t => t.Project == id)) return;
            next = _tabs.Values.OrderByDescending(t => t.Took).Select(t => (Guid?)t.Project).FirstOrDefault();
        }
        if (next is { } other)
        {
            try
            {
                OpenProject(other);
                return;
            }
            catch (ClipperException) { }
        }
        CloseProject(id);
    }

    /// <summary>A tab's event stream ended (closed, reloaded or cut): it shows nothing any more, and nothing stops (D144).</summary>
    public void ForgetTab(string tab)
    {
        lock (_acquisitionSync)
        {
            var left = _tabStreams.GetValueOrDefault(tab) - 1;
            if (left > 0) { _tabStreams[tab] = left; return; }
            _tabStreams.Remove(tab);
            _tabs.Remove(tab);
        }
        // M8: a closed tab closes its assistant's panel.
        CloseAssistant(tab);
    }

    /// <summary>A tab's event stream started; <see cref="ForgetTab"/> is called when it ends.</summary>
    public void TabStreamOpened(string tab)
    {
        lock (_acquisitionSync) _tabStreams[tab] = _tabStreams.GetValueOrDefault(tab) + 1;
    }

    // ------------------------------------------------------------------ uploads (D157)

    /// <summary>Receives a file dropped in the browser into the project's «uploads» folder; its path is then added as a file
    /// source. Only video and audio files are taken. A failed or cut upload leaves nothing behind.</summary>
    public async Task<UploadDto> ReceiveUploadAsync(Guid projectId, string? fileName, Stream content, CancellationToken cancellation = default)
    {
        var name = Path.GetFileName((fileName ?? "").Replace('\\', '/').Split('/')[^1]).Trim();
        if (name.Length == 0 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.IndexOfAny(['<', '>', ':', '"', '|', '?', '*']) >= 0)
            throw new ClipperException(ErrorCodes.SourcePathInvalid, fileName ?? "", ClipperException.Arg("path", fileName ?? ""));
        if (ProjectName.IsReservedDeviceName(Path.GetFileNameWithoutExtension(name)) || name.EndsWith('.'))
            throw new ClipperException(ErrorCodes.SourcePathInvalid, name, ClipperException.Arg("path", name));
        if (!MediaFiles.IsMedia(name)) throw new ClipperException(ErrorCodes.SourceFileUnsupported, name, ClipperException.Arg("name", name));
        string target;
        string holder;
        lock (_sync)
        {
            holder = Path.Combine(ProjectFolder(projectId), UploadsFolder, Guid.NewGuid().ToString("N"));
            target = Path.Combine(holder, name);
            Directory.CreateDirectory(holder);
            lock (_uploading) _uploading.Add(holder);
        }
        try
        {
            await using (var file = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1 << 16, useAsync: true))
                await content.CopyToAsync(file, 1 << 20, cancellation).ConfigureAwait(false);
            return new UploadDto(target, name);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            try { Directory.Delete(holder, recursive: true); }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
            if (ex is OperationCanceledException) throw;
            if (IsDiskFull(ex)) throw new ClipperException(ErrorCodes.SourceDiskFull, ex.Message, ClipperException.Arg("path", target), ex);
            throw new ClipperException(ErrorCodes.SourceCopyFailed, ex.Message, ClipperException.Arg("name", name), ex);
        }
        finally
        {
            lock (_uploading) _uploading.Remove(holder);
        }
    }

    /// <summary>An uploaded file's current path: the origin recorded as «…\uploads\&lt;id&gt;\&lt;name&gt;» of this project, read under
    /// the project's folder as it is now, so a renamed or moved project still finds it. Null for any other origin.</summary>
    static string? UploadPath(string folder, string origin)
    {
        var holder = Path.GetDirectoryName(origin);
        if (holder is null || !Guid.TryParseExact(Path.GetFileName(holder), "N", out _)) return null;
        if (!string.Equals(Path.GetFileName(Path.GetDirectoryName(holder)), UploadsFolder, StringComparison.OrdinalIgnoreCase)) return null;
        return Path.Combine(folder, UploadsFolder, Path.GetFileName(holder), Path.GetFileName(origin));
    }

    /// <summary>A file source's original: an uploaded one under the project's current folder, any other where it was chosen.</summary>
    string UploadedOrigin(Job job, SourceRecord source)
    {
        string folder;
        lock (_sync) folder = ProjectFolder(job.ProjectId);
        return UploadPath(folder, source.Origin) is { } upload && File.Exists(upload) ? upload : source.Origin;
    }

    /// <summary>Deletes uploads whose audio copy is made or whose source is gone, and uploads no source ever named after
    /// <see cref="UnclaimedUploadKept"/>. Inside the Engine's lock; a file in use stays for the next sweep.</summary>
    int SweepUploads(string folder)
    {
        var root = Path.Combine(folder, UploadsFolder);
        if (!Directory.Exists(root)) return 0;
        var data = ProjectStore.ReadSources(folder);
        var waiting = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var named = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var source in data.Sources.Where(s => s.Kind == SourceKind.File))
        {
            if (UploadPath(folder, source.Origin) is not { } upload) continue;
            var holder = Path.GetDirectoryName(upload)!;
            named.Add(holder);
            if (data.ItemsOf(source.Id).Any(i => !i.Copied && i.State != SourceItemState.Duplicate)) waiting.Add(holder);
        }
        var removed = 0;
        // The folder's own creation time is the file system's clock, so its age is measured against the same clock.
        var now = DateTime.UtcNow;
        foreach (var holder in Directory.EnumerateDirectories(root).ToList())
        {
            lock (_uploading) if (_uploading.Contains(holder)) continue;
            if (waiting.Contains(holder)) continue;
            if (!named.Contains(holder) && now - Directory.GetCreationTimeUtc(holder) < UnclaimedUploadKept) continue;
            try
            {
                Directory.Delete(holder, recursive: true);
                removed++;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        try { if (!Directory.EnumerateFileSystemEntries(root).Any()) Directory.Delete(root); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return removed;
    }

    /// <summary>A file source's upload that is no longer needed (its source removed, or dropped as a duplicate), deleted at once;
    /// nothing for any other origin. Inside the Engine's lock; never fails what called it.</summary>
    void DropUpload(string folder, string origin)
    {
        if (UploadPath(folder, origin) is not { } upload) return;
        var holder = Path.GetDirectoryName(upload)!;
        lock (_uploading) if (_uploading.Contains(holder)) return;
        try { if (Directory.Exists(holder)) Directory.Delete(holder, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        SweepUploadsQuietly(folder);
    }

    /// <summary>The uploads sweep where a copy was placed; never fails what called it.</summary>
    void SweepUploadsQuietly(string folder)
    {
        try { SweepUploads(folder); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ClipperException)
        {
            SafeLog(DiagnosticLevels.Warning, EventCodes.RetentionFailed, ClipperException.Arg("path", folder), ex.Message);
        }
    }

}
