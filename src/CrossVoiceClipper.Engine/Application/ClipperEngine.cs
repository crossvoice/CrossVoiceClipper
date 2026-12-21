using System.Security.Cryptography;
using System.Text;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Diagnostics;
using CrossVoiceClipper.Engine.Infrastructure.FileSystem;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

public sealed class EngineOptions
{
    /// <summary>Application data folder: the application database and diagnostics.</summary>
    public required string DataDirectory { get; init; }
    public TimeProvider Time { get; init; } = TimeProvider.System;
    /// <summary>Copy and verify when moving the library even within one volume (tests).</summary>
    public bool ForceCopyOnMove { get; init; }
    internal IRecycleBin? RecycleBin { get; init; }
    /// <summary>Model provisioning and the LLM runtime (S1).</summary>
    public ModelsOptions Models { get; init; } = new();
    /// <summary>Sources and their acquisition (S3).</summary>
    public SourcesOptions Sources { get; init; } = new();
    /// <summary>Preparation and voices (S4).</summary>
    public VoicesOptions Voices { get; init; } = new();
    /// <summary>Extraction and clips (S5).</summary>
    public ExtractionOptions Extraction { get; init; } = new();
    /// <summary>Exports (S8).</summary>
    public ExportOptions Exports { get; init; } = new();
    /// <summary>Error reports (S10).</summary>
    public ReportsOptions Reports { get; init; } = new();
    /// <summary>The assistant (M8).</summary>
    public AssistantOptions Assistant { get; init; } = new();
    /// <summary>The built-in templates of «this Clipper»; tests give later versions (D72).</summary>
    internal IReadOnlyList<Infrastructure.Categories.BuiltInTemplate>? BuiltInTemplates { get; init; }
}

/// <summary>The Engine's use cases: settings, the library root and projects (S0), models
/// (S1), category templates with each project's categories (S2), and sources with their acquisition
/// (S3). Every call is serialized, so a rename never races a delete or a library move. Failures are
/// typed <see cref="ClipperException"/>s.</summary>
public sealed partial class ClipperEngine
{
    readonly object _sync = new();
    readonly AppStore _app;
    readonly DiagnosticsStore _diagnostics;
    readonly IRecycleBin _recycleBin;
    readonly TimeProvider _time;
    readonly bool _forceCopy;
    readonly string _dataDirectory;
    bool? _libraryAvailable;
    string? _libraryAvailableRoot;

    public ClipperEngine(EngineOptions options)
    {
        Directory.CreateDirectory(options.DataDirectory);
        _time = options.Time;
        _dataDirectory = options.DataDirectory;
        _forceCopy = options.ForceCopyOnMove;
        // L1: Windows' Recycle Bin, or the freedesktop.org Trash on Linux.
        _recycleBin = options.RecycleBin ?? (OperatingSystem.IsWindows() ? new WindowsRecycleBin() : FreedesktopTrash.ForCurrentUser());
        _diagnostics = new DiagnosticsStore(options.DataDirectory, _time);
        _app = new AppStore(options.DataDirectory);
        _app.Initialize();
        SyncInstallerLanguage(_app.Get(AppStore.KeyLanguage));
        _builtIns = options.BuiltInTemplates ?? Infrastructure.Categories.BuiltInTemplates.All;
        SyncBuiltInTemplates();
        MigrateVoiceScale();
        // S9: a library move a closed Clipper interrupted is put right before anything reads the library.
        RecoverLibraryMove();
        var pruned = _diagnostics.Prune();
        if (pruned > 0) Log(DiagnosticLevels.Info, EventCodes.DiagnosticsPruned, ClipperException.Arg("files", pruned.ToString()));
        InitializeModels(options);
        InitializeSources(options);
        InitializeVoices(options);
        InitializeExtraction(options);
        InitializeComposer(options);
        InitializeExports(options);
        InitializeReports(options);
        InitializeAssistant(options);
    }

    /// <summary>Raised for every change and progress step; the Host streams these to clients.</summary>
    public event Action<HostEventDto>? EventRaised;

    // ------------------------------------------------------------------ diagnostics

    public DiagnosticEventDto Log(string level, string code, IReadOnlyDictionary<string, string>? args = null, string? detail = null, string source = "host")
    {
        var item = _diagnostics.Append(level, code, args, detail, source);
        Raise(HostEventKinds.DiagnosticsAdded);
        return item;
    }

    public void Report(IEnumerable<DiagnosticEventDto> items)
    {
        foreach (var item in items) _diagnostics.Append(item with { Source = string.IsNullOrWhiteSpace(item.Source) ? "desktop" : item.Source });
        Raise(HostEventKinds.DiagnosticsAdded);
    }

    public IReadOnlyList<DiagnosticEventDto> ReadDiagnostics() => _diagnostics.Read();

    public string DiagnosticsFolder => _diagnostics.FolderPath;

    /// <summary>S11.1 (D175, D176 112 A): Clipper's license and the third-party components, for Ajustes' «Licencias».</summary>
    public LicensesDto Licenses() => Infrastructure.Licenses.Licenses.Read();

    // ------------------------------------------------------------------ settings

    public SettingsDto GetSettings()
    {
        lock (_sync)
        {
            return new SettingsDto(
                _app.Get(AppStore.KeyLanguage),
                _app.Get(AppStore.KeyLibraryRoot),
                _app.Get(AppStore.KeyFirstStartCompleted) == "true");
        }
    }

    /// <summary>S11.2 (D179): the installed copy's installer speaks the saved language at the next update (Windows only).</summary>
    static void SyncInstallerLanguage(string? language)
    {
        if (OperatingSystem.IsWindows()) Infrastructure.Platform.InstalledCopy.SyncLanguage(language);
    }

    public SettingsDto SetLanguage(string language)
    {
        lock (_sync)
        {
            if (!Languages.IsSupported(language))
                throw new ClipperException(ErrorCodes.LanguageUnsupported, language, ClipperException.Arg("language", language ?? ""));
            _app.Set((AppStore.KeyLanguage, language));
            SyncInstallerLanguage(language);
            Log(DiagnosticLevels.Info, EventCodes.LanguageChanged, ClipperException.Arg("language", language));
            Raise(HostEventKinds.SettingsChanged);
            return GetSettings();
        }
    }

    /// <summary>First start, step 1 (screen 11 A): the language and the library folder, which is
    /// created when it does not exist.</summary>
    public SettingsDto CompleteFirstStart(FirstStartRequest request)
    {
        lock (_sync)
        {
            if (!Languages.IsSupported(request.Language))
                throw new ClipperException(ErrorCodes.LanguageUnsupported, request.Language, ClipperException.Arg("language", request.Language ?? ""));
            var root = Folders.Normalize(request.LibraryRoot);
            if (!Folders.CanWrite(root, create: true))
                throw new ClipperException(ErrorCodes.LibraryNotWritable, root, ClipperException.Arg("path", root));
            _app.Set((AppStore.KeyLanguage, request.Language), (AppStore.KeyLibraryRoot, root), (AppStore.KeyFirstStartCompleted, "true"));
            SyncInstallerLanguage(request.Language);
            Log(DiagnosticLevels.Info, EventCodes.FirstStartCompleted, ClipperException.Arg("path", root));
            Raise(HostEventKinds.SettingsChanged);
            Raise(HostEventKinds.LibraryChanged);
            return GetSettings();
        }
    }

    // ------------------------------------------------------------------ shared helpers

    void Raise(string kind, IReadOnlyDictionary<string, string>? data = null)
    {
        if (kind is HostEventKinds.ProjectsChanged or HostEventKinds.LibraryChanged) _usage = null;
        EventRaised?.Invoke(new HostEventDto(kind, data ?? new Dictionary<string, string>()));
        FollowEvents(kind);
    }

    string? ConfiguredRoot() => _app.Get(AppStore.KeyLibraryRoot);

    string RequireRoot()
    {
        var root = ConfiguredRoot() ?? throw new ClipperException(ErrorCodes.LibraryNotConfigured);
        if (!Directory.Exists(root))
            throw new ClipperException(ErrorCodes.LibraryRootUnavailable, $"{root} does not exist or is not reachable", ClipperException.Arg("path", root));
        return root;
    }

    sealed record ScannedProject(string Folder, ProjectRecord? Record, string? Problem)
    {
        public string FolderName => Path.GetFileName(Folder);
        public Guid Id => Record?.Id ?? StableId(Folder);
    }

    // Folders set aside while renaming or deleting; never listed as projects.
    const string RenamingMarker = ".renaming-";
    const string DeletingMarker = ".deleting-";

    /// <summary>The projects of a library: its subfolders that hold a project database. A
    /// folder that cannot be read, or that repeats another project's identity (a manual copy),
    /// is listed with a problem instead of being hidden.</summary>
    static List<ScannedProject> Scan(string root)
    {
        IEnumerable<string> folders;
        try
        {
            folders = Directory.EnumerateDirectories(root).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ClipperException(ErrorCodes.LibraryRootUnavailable, ex.Message, ClipperException.Arg("path", root), ex);
        }
        var result = new List<ScannedProject>();
        foreach (var folder in folders)
        {
            var name = Path.GetFileName(folder);
            if (IsAside(name)) continue;
            if (!ProjectStore.IsProjectFolder(folder)) continue;
            try
            {
                result.Add(new ScannedProject(folder, ProjectStore.Read(folder), null));
            }
            catch (ClipperException ex)
            {
                result.Add(new ScannedProject(folder, null, ex.Code));
            }
        }
        return ResolveCopies(result);
    }

    /// <summary>Folders that share one identity (a copy made outside Clipper): the folder whose
    /// name is the one its stored name maps to keeps the identity, whatever the folder order.
    /// When that does not single one out, every copy is flagged, so the user chooses.</summary>
    static List<ScannedProject> ResolveCopies(List<ScannedProject> projects)
    {
        var shared = projects.Where(p => p.Record is not null).GroupBy(p => p.Record!.Id).Where(g => g.Count() > 1).ToList();
        if (shared.Count == 0) return projects;
        var flagged = new HashSet<ScannedProject>();
        foreach (var group in shared)
        {
            var owners = group.Where(p => ProjectName.SameName(p.FolderName, ProjectName.ToFolderName(p.Record!.Name))).ToList();
            foreach (var copy in group.Where(p => owners.Count != 1 || !ReferenceEquals(p, owners[0]))) flagged.Add(copy);
        }
        return projects.Select(p => flagged.Contains(p) ? new ScannedProject(p.Folder, null, ErrorCodes.ProjectDuplicate) : p).ToList();
    }

    static Guid StableId(string folder) =>
        new(MD5.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(folder).ToUpperInvariant())));

    ProjectDto ToDto(ScannedProject project) => ToDto(project, TemplatesById());

    ProjectDto ToDto(ScannedProject project, IReadOnlyDictionary<string, TemplateRow> templates)
    {
        var size = SafeMeasure(project.Folder);
        var clips = project.Record is null ? (Total: 0, Pending: 0) : SafeClipCount(project.Folder);
        return new ProjectDto(
            project.Id,
            project.Record?.Name ?? project.FolderName,
            project.FolderName,
            project.Folder,
            project.Record?.CreatedUtc ?? Directory.GetCreationTimeUtc(project.Folder),
            project.Record?.OpenedUtc,
            size.Bytes,
            project.Problem,
            TemplateInfo(project.Record?.Template, project.Record?.Template is { } link ? templates.GetValueOrDefault(link.TemplateId) : null),
            project.Record is null ? 0 : SafeSourceCount(project.Folder))
        {
            ClipCount = clips.Total,
            PendingCount = clips.Pending,
            VoiceCount = project.Record is null ? 0 : SafeVoiceCount(project.Folder),
            Cover = project.Record is null ? null : CoverKey(project.Folder),
        };
    }

    static int SafeVoiceCount(string folder)
    {
        try { return ProjectStore.CountVoices(folder); }
        catch (ClipperException) { return 0; }
    }

    static (int Total, int Pending) SafeClipCount(string folder)
    {
        try { return ProjectStore.CountClips(folder); }
        catch (ClipperException) { return (0, 0); }
    }

    static int SafeSourceCount(string folder)
    {
        try { return ProjectStore.ReadSources(folder).Sources.Count; }
        catch (ClipperException) { return 0; }
    }

    static FolderSize SafeMeasure(string folder)
    {
        try { return Folders.Measure(folder); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return new FolderSize(0, 0); }
    }
}
