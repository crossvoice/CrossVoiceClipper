using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.FileSystem;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Media;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

public sealed class SourcesOptions
{
    /// <summary>Where acquisition stages its downloads and copies; by default «work\sources» under
    /// the application data. It is emptied at every start (retention).</summary>
    public string? WorkFolder { get; init; }
    /// <summary>How long a new file in a watched folder must stay unchanged before it is added.</summary>
    public TimeSpan WatchSettle { get; init; } = TimeSpan.FromSeconds(3);
    /// <summary>How often a watched folder that cannot be reached is looked for again.</summary>
    public TimeSpan OriginRecheck { get; init; } = TimeSpan.FromSeconds(30);
    /// <summary>How long acquisition waits after a full disk before it tries again.</summary>
    public TimeSpan DiskRetry { get; init; } = TimeSpan.FromSeconds(30);
    /// <summary>How long a file that failed waits before it can be picked again when its failure
    /// could not be stored, and how long a file still being written waits.</summary>
    public TimeSpan FailureBackoff { get; init; } = TimeSpan.FromSeconds(30);
    public TimeSpan BusyBackoff { get; init; } = TimeSpan.FromSeconds(5);
    internal IMediaTools? Media { get; init; }
    internal ILinkTool? Links { get; init; }
    internal ILanguageDetector? Language { get; init; }
}

/// <summary>Slice S3: a project's sources and their acquisition (D25, D76–D78, D80). Each file is
/// downloaded (links), copied once as 48 kHz mono FLAC into the project, identified by its decoded
/// audio, and its language detected from five pieces, until it is ready for preparation (S4). Only
/// the open project is acquired and watched; one file at a time. The worker changes only the
/// columns it owns, on the row as it is at that moment, so a hand choice made meanwhile is kept.</summary>
public sealed partial class ClipperEngine
{
    const string SourcesFolder = "sources";
    const long MinRangeMs = 2000;
    static readonly TimeSpan LinkToolDaily = TimeSpan.FromDays(1);
    static readonly TimeSpan LinkToolAfterFailure = TimeSpan.FromHours(1);

    IMediaTools _media = null!;
    ILinkTool _links = null!;
    ILanguageDetector _language = null!;
    string _workFolder = null!;
    TimeSpan _watchSettle;
    TimeSpan _diskRetry;
    TimeSpan _failureBackoff;
    TimeSpan _busyBackoff;
    FolderWatchSet _watch = null!;
    readonly SemaphoreSlim _linkToolRefresh = new(1, 1);

    /// <summary>Guards the acquisition state below; taken inside the Engine's lock, never around it.</summary>
    readonly object _acquisitionSync = new();
    Guid? _openProject;
    bool _working;
    bool _workAgain;
    CancellationTokenSource? _currentJob;
    /// <summary>The running job's project: a copy's files and sources have the ids of its original's (M5).</summary>
    Guid? _currentProject;
    Guid? _currentItem;
    Guid? _currentSource;
    readonly Dictionary<Guid, int> _progress = [];
    long _lastSourcesProgress;
    (string Code, IReadOnlyDictionary<string, string> Args)? _blocking;
    DateTimeOffset _blockedUntil;
    /// <summary>Files not to pick again before a tick count: a failure, or a file still being written.</summary>
    readonly Dictionary<Guid, long> _retryAfter = [];
    readonly Dictionary<string, LinkInfo> _linkChecks = new(StringComparer.Ordinal);
    /// <summary>New files seen in a watched folder, by path: their size and time, and when they were
    /// first seen that way (a monotonic tick count, so a clock change never settles a file early).</summary>
    readonly Dictionary<string, (long Size, DateTime Write, long SeenTicks)> _settling = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>One scan per watched folder at a time; a change during a scan asks for one more.</summary>
    readonly HashSet<Guid> _scanning = [];
    readonly HashSet<Guid> _scanAgain = [];
    readonly HashSet<Guid> _scanLater = [];

    void InitializeSources(EngineOptions options)
    {
        var sources = options.Sources;
        _media = sources.Media ?? new FfmpegMediaTools(() => _store.FfmpegExe, () => _store.FfprobeExe);
        if (sources.Links is null)
        {
            var http = options.Models.Http is null ? new HttpClient() : new HttpClient(options.Models.Http, disposeHandler: false);
            http.Timeout = TimeSpan.FromMinutes(3);
            http.DefaultRequestHeaders.UserAgent.ParseAdd("CrossVoiceClipper/1.0");
            _links = new YtDlpLinkTool(() => _store.YtDlpExe, () => _store.DenoExe, () => _store.FfmpegFolder, new YtDlpUpdater(http, () => _store.YtDlpExe));
        }
        else _links = sources.Links;
        // S4: one supervisor of the inference process, shared by language detection and preparation.
        _inference = new InferenceHost(() => new InferencePaths(
            _store.PythonExe, options.Models.InferenceScript ?? Path.Combine(AppContext.BaseDirectory, "inference", "clipper_inference.py"),
            _store.Root, Path.Combine(_logsFolder, "inference.log"), ChosenGpu()));
        _language = sources.Language ?? new InferenceLanguageDetector(AudioEngineReady, _inference);
        _workFolder = sources.WorkFolder ?? Path.Combine(options.DataDirectory, "work", "sources");
        _watchSettle = sources.WatchSettle;
        _diskRetry = sources.DiskRetry;
        _failureBackoff = sources.FailureBackoff;
        _busyBackoff = sources.BusyBackoff;
        // Retention: staged downloads and copies never survive a restart; their files start again.
        try { if (Directory.Exists(_workFolder)) Directory.Delete(_workFolder, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        Directory.CreateDirectory(_workFolder);
        _watch = new FolderWatchSet(TimeSpan.FromMilliseconds(Math.Min(1000, Math.Max(50, _watchSettle.TotalMilliseconds / 3))), sources.OriginRecheck);
        _watch.Changed += id => _ = Task.Run(() => ScanWatchedFolder(id));
        _watch.AvailabilityChanged += OnFolderAvailability;
    }

    /// <summary>Diagnostics from the worker and the watchers never stop them, even on a full disk.</summary>
    void SafeLog(string level, string code, IReadOnlyDictionary<string, string>? args = null, string? detail = null)
    {
        try { Log(level, code, args, detail); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ClipperException) { }
    }

    // ------------------------------------------------------------------ reading (41 B)

    public ProjectSourcesDto GetSources(Guid projectId)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            return SourcesDto(projectId, folder, ProjectStore.ReadSources(folder));
        }
    }

    /// <summary>The files the project uses: files dropped as duplicates inside a folder are kept as hidden rows (so watching does
    /// not add them again) and never shown; D235: excluded files are shown (<see cref="Shown"/>) but never acquired, prepared,
    /// extracted, recognized or offered again.</summary>
    static IEnumerable<SourceItemRecord> Visible(ProjectSources data, Guid sourceId) =>
        data.ItemsOf(sourceId).Where(i => i.State != SourceItemState.Duplicate && !i.Excluded);

    /// <summary>The files the Sources tab lists: every one but the hidden duplicates, excluded ones included (D235).</summary>
    static IEnumerable<SourceItemRecord> Shown(ProjectSources data, Guid sourceId) =>
        data.ItemsOf(sourceId).Where(i => i.State != SourceItemState.Duplicate);

    ProjectSourcesDto SourcesDto(Guid projectId, string folder, ProjectSources data)
    {
        Dictionary<Guid, int> progress;
        (string Code, IReadOnlyDictionary<string, string> Args)? blocking;
        lock (_acquisitionSync)
        {
            progress = _currentProject == projectId ? new(_progress) : [];
            blocking = _openProject == projectId ? _blocking : null;
        }
        var recognition = RecognitionFor(projectId, folder, data);
        var modelsReady = _preparer.Ready;
        var paused = WorkPaused(folder);
        var repeats = RepeatsFor(projectId, folder, data, recognition);
        var secondPass = SecondPassWaiting(folder);
        var sources = data.Sources.Select(s => SourceDto(projectId, folder, s, Shown(data, s.Id).ToList(), progress, recognition, modelsReady, paused, repeats, secondPass)).ToList();
        var durations = sources.SelectMany(s => s.Items).Where(i => i.DurationMs is not null).Select(i => i.DurationMs!.Value).ToList();
        return new ProjectSourcesDto(projectId, sources, sources.Sum(s => s.AudioBytes), durations.Count == 0 ? null : durations.Sum(),
            _media.Ready && _links.Ready, _language.Ready, blocking?.Code, blocking?.Args ?? new Dictionary<string, string>(), repeats?.Summary);
    }

    SourceDto SourceDto(Guid projectId, string folder, SourceRecord source, IReadOnlyList<SourceItemRecord> items, IReadOnlyDictionary<Guid, int> progress,
        Recognition recognition, bool modelsReady, bool paused, RepeatsView? repeats, IReadOnlySet<Guid> secondPass)
    {
        var itemDtos = items.Select(i => WithPreparation(projectId, ItemDto(folder, source, i, progress), source, i, recognition, modelsReady, secondPass)
            with
            {
                Paused = PausedItem(projectId, i, paused),
                Repeats = repeats?.Of.GetValueOrDefault(i.Id),
                LeftOverFor = repeats is not null && repeats.LeftOver.TryGetValue(i.Id, out var kept) ? kept : null,
            }).ToList();
        var known = itemDtos.Select(i => i.Language.Code).Where(c => c is not null).Distinct().ToList();
        var language = source.ManualLanguage ?? (known.Count == 1 ? known[0] : null);
        var range = source.RangeStartMs is { } start && source.RangeEndMs is { } end ? new SourceRangeDto(start, end) : null;
        return new SourceDto(source.Id, source.Kind, source.Name, source.Origin, source.AddedUtc, itemDtos,
            range, language, source.ManualLanguage is not null,
            source.ManualLanguage is null && known.Count > 1, source.Kind == SourceKind.Folder && !_watch.IsAvailable(source.Id),
            items.Sum(i => i.AudioBytes ?? 0), source.Kind == SourceKind.File && UploadPath(folder, source.Origin) is not null,
            GoneNotice: items.Count(i => i.Gone && !i.GoneKept && !i.Excluded));
    }

    static SourceItemDto ItemDto(string folder, SourceRecord source, SourceItemRecord item, IReadOnlyDictionary<Guid, int> progress)
    {
        var manual = item.ManualLanguage ?? source.ManualLanguage;
        var language = manual is not null
            ? new SourceLanguageDto(manual, true, false, 0, 0)
            : new SourceLanguageDto(item.DetectedLanguage, false,
                item.DetectedLanguage is not null && LanguageDetection.IsDoubtful(item.LanguageAgreeing, item.LanguageCounted),
                item.LanguageAgreeing, item.LanguageCounted);
        int? percent = item.State is SourceItemState.Downloading or SourceItemState.Copying && progress.TryGetValue(item.Id, out var p) ? p : null;
        return new SourceItemDto(item.Id, item.Name, item.RelativePath, item.DurationMs, item.State, percent, item.ErrorCode,
            item.ErrorArgs ?? new Dictionary<string, string>(), language, item.AudioBytes ?? 0,
            item.AudioFile is null ? null : AudioPath(folder, item.AudioFile), item.AddedByWatch, Track: TrackUsed(item),
            Gone: item.Gone, GoneKept: item.GoneKept, Excluded: item.Excluded);
    }

    /// <summary>S4: a file's preparation and the voices heard in it (53 A).</summary>
    SourceItemDto WithPreparation(Guid projectId, SourceItemDto dto, SourceRecord source, SourceItemRecord item, Recognition recognition, bool modelsReady, IReadOnlySet<Guid> secondPass)
    {
        // D235: an excluded file is not prepared; its row says it is excluded.
        if (item.Excluded) return dto;
        var (state, percent, error) = PreparationOf(projectId, source, item, recognition.Preparation(item.Id), modelsReady, secondPass.Contains(item.Id));
        return dto with
        {
            Preparation = state, PreparationPercent = percent, PreparationErrorCode = error,
            Voices = state == PreparationState.Prepared ? recognition.ItemVoices(item.Id) : null,
        };
    }

    static string AudioPath(string projectFolder, string relative) => Path.Combine(projectFolder, relative.Replace('/', Path.DirectorySeparatorChar));

    string ProjectFolder(Guid projectId) => Readable(Find(RequireRoot(), projectId)).Folder;

    // ------------------------------------------------------------------ adding (42 A, 42 C)

    /// <summary>Adds files (one source each), a folder (one source, watched) or a link (D25, D80).
    /// Paths that are not video or audio files are skipped and reported. A folder is listed before
    /// the Engine's lock is taken, so a slow drive does not hold every other call.</summary>
    public SourcesAddedDto AddSources(Guid projectId, SourceAddRequest request)
    {
        // A folder's files are listed outside the lock.
        string? folderPath = null;
        IReadOnlyList<string> folderFiles = [];
        if (request.Kind == SourceKind.Folder)
        {
            folderPath = request.Paths is [var single] && !string.IsNullOrWhiteSpace(single) ? Path.GetFullPath(single)
                : throw new ClipperException(ErrorCodes.SourcePathInvalid, "a folder source takes one folder");
            if (!Directory.Exists(folderPath)) throw new ClipperException(ErrorCodes.SourcePathInvalid, folderPath, ClipperException.Arg("path", folderPath));
            // M2 (176 D, 177 A): never a folder of Clipper's library, never more than SourceFolderLimit files.
            folderFiles = CheckedFolderFiles(folderPath);
            if (folderFiles.Count == 0) throw new ClipperException(ErrorCodes.SourceFolderEmpty, folderPath, ClipperException.Arg("name", Path.GetFileName(folderPath)));
        }

        SourcesAddedDto result;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var data = ProjectStore.ReadSources(folder);
            var position = data.Sources.Count == 0 ? 0 : data.Sources.Max(s => s.Position) + 1;
            var now = _time.GetUtcNow();
            var added = new List<Guid>();
            var skipped = new List<string>();
            switch (request.Kind)
            {
                case SourceKind.File:
                {
                    // L3.2 (D157): an uploaded file's path from before a rename or a move of the project is read under its current folder.
                    var paths = (request.Paths ?? []).Where(p => !string.IsNullOrWhiteSpace(p)).Select(Path.GetFullPath)
                        .Select(p => !File.Exists(p) && UploadPath(folder, p) is { } moved && File.Exists(moved) ? moved : p).ToList();
                    if (paths.Count == 0) throw new ClipperException(ErrorCodes.SourcePathInvalid, "no file given");
                    var valid = new List<string>();
                    foreach (var path in paths)
                    {
                        if (!File.Exists(path))
                        {
                            if (paths.Count == 1) throw new ClipperException(ErrorCodes.SourcePathInvalid, path, ClipperException.Arg("path", path));
                            skipped.Add(path);
                        }
                        else if (!MediaFiles.IsMedia(path)) skipped.Add(path);
                        else valid.Add(path);
                    }
                    if (valid.Count == 0)
                        throw new ClipperException(ErrorCodes.SourceFileUnsupported, string.Join(", ", paths), ClipperException.Arg("name", Path.GetFileName(paths[0])));
                    foreach (var path in valid)
                    {
                        var source = new SourceRecord(Guid.NewGuid(), SourceKind.File, Path.GetFileNameWithoutExtension(path), path, now, position++, null, null, null,
                            TrackJson(request.Track));
                        ProjectStore.AddSource(folder, source, [new SourceItemRecord(Guid.NewGuid(), source.Id, Path.GetFileName(path), null, 0, now, false)]);
                        added.Add(source.Id);
                    }
                    break;
                }
                case SourceKind.Folder:
                {
                    var path = folderPath!;
                    // The same folder, one inside it or one that holds it would hold the same files twice.
                    if (data.Sources.FirstOrDefault(s => s.Kind == SourceKind.Folder && Folders.Nested(s.Origin, path)) is { } same)
                        throw new ClipperException(ErrorCodes.SourceDuplicate, path, new Dictionary<string, string> { ["name"] = Path.GetFileName(path), ["source"] = same.Name });
                    var name = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar)) is { Length: > 0 } n ? n : path;
                    var source = new SourceRecord(Guid.NewGuid(), SourceKind.Folder, name, path, now, position, null, null, null, TrackJson(request.Track));
                    var items = folderFiles.Select((f, i) => new SourceItemRecord(Guid.NewGuid(), source.Id, Path.GetFileName(f), Path.GetRelativePath(path, f), i, now, false)).ToList();
                    ProjectStore.AddSource(folder, source, items);
                    added.Add(source.Id);
                    break;
                }
                case SourceKind.Link:
                {
                    var (url, _) = LinkRules.Parse(request.Url);
                    if (data.Sources.FirstOrDefault(s => s.Kind == SourceKind.Link && string.Equals(s.Origin, url, StringComparison.Ordinal)) is { } same)
                        throw new ClipperException(ErrorCodes.SourceDuplicate, url, new Dictionary<string, string> { ["name"] = same.Name, ["source"] = same.Name });
                    LinkInfo? info;
                    lock (_acquisitionSync) _linkChecks.TryGetValue(url, out info);
                    var name = string.IsNullOrWhiteSpace(info?.Title) ? url : info!.Title!;
                    var source = new SourceRecord(Guid.NewGuid(), SourceKind.Link, name, url, now, position, null, null, null);
                    ProjectStore.AddSource(folder, source, [new SourceItemRecord(Guid.NewGuid(), source.Id, name, null, 0, now, false, DurationMs: info?.DurationMs)]);
                    added.Add(source.Id);
                    break;
                }
                default:
                    throw new ClipperException(ErrorCodes.InvalidRequest, request.Kind.ToString());
            }
            foreach (var id in added) Log(DiagnosticLevels.Info, EventCodes.SourceAdded, new Dictionary<string, string> { ["kind"] = request.Kind.ToString(), ["source"] = id.ToString("D") });
            RaiseSources(projectId);
            result = new SourcesAddedDto(SourcesDto(projectId, folder, ProjectStore.ReadSources(folder)), added, skipped);
        }
        if (request.Kind == SourceKind.Folder) RefreshWatch();
        KickAcquisition();
        return result;
    }

    static string? TrackJson(SourceTrackChoice? choice) => choice is null ? null : JsonSerializer.Serialize(choice);

    /// <summary>S9 (91 A): the audio tracks of the files or folder about to be added, read before anything is added, so the
    /// dialog asks which one only when they bring several. Up to <see cref="TrackProbeLimit"/> files of a folder are read.</summary>
    public async Task<TrackProbeDto> ProbeTracksAsync(Guid projectId, TrackProbeRequest request, CancellationToken cancellation = default)
    {
        lock (_sync) ProjectFolder(projectId);
        if (!_media.Ready) return new TrackProbeDto(0, 0, [], [], null);
        IReadOnlyList<string> files;
        try
        {
            files = request.Kind == SourceKind.Folder
                ? request.Paths is [var folder] && Directory.Exists(folder) ? MediaFiles.Enumerate(Path.GetFullPath(folder), LibrarySkip(folder)) : []
                : [.. request.Paths.Where(p => !string.IsNullOrWhiteSpace(p) && File.Exists(p) && MediaFiles.IsMedia(p)).Select(Path.GetFullPath)];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { files = []; }
        var probed = new List<(string, IReadOnlyList<AudioTrackDto>)>();
        foreach (var file in files.Take(TrackProbeLimit))
            probed.Add((file, await _media.ProbeTracksAsync(file, cancellation).ConfigureAwait(false)));
        var summary = AudioTracks.Summarize(probed);
        return summary.Sample is { } sample ? summary with { SampleDurationMs = await _media.DurationMsAsync(sample, cancellation).ConfigureAwait(false) } : summary;
    }

    const int TrackProbeLimit = 200;

    /// <summary>S9 (91 A «Escuchar»): a piece of a track of a file not added yet, decoded by the Host as S4's listening, at
    /// most 30 s.</summary>
    public Task<byte[]> TrackAudioAsync(TrackAudioRequest request, CancellationToken cancellation = default)
    {
        if (!File.Exists(request.Path) || !MediaFiles.IsMedia(request.Path))
            throw new ClipperException(ErrorCodes.SourcePathInvalid, request.Path, ClipperException.Arg("path", request.Path));
        if (request.Track < 0 || request.StartMs < 0 || request.LengthMs is <= 0 or > 30_000)
            throw new ClipperException(ErrorCodes.InvalidRequest, $"track {request.Track} {request.StartMs}+{request.LengthMs}");
        return _media.DecodeTrackAsync(request.Path, request.Track, request.StartMs, request.LengthMs, cancellation);
    }

    /// <summary>Reads a link before it is added (42 A): its title, length and the size of its audio,
    /// or the reason it is refused. Nothing is downloaded.</summary>
    public async Task<LinkCheckDto> CheckLinkAsync(string url, CancellationToken cancellation = default)
    {
        string parsed, site;
        try { (parsed, site) = LinkRules.Parse(url); }
        catch (ClipperException ex) { return new LinkCheckDto(url, false, ex.Code, null, null, null, null, null); }
        if (!_links.Ready) throw new ClipperException(ErrorCodes.SourceToolsMissing, "yt-dlp or Deno is not installed");
        await RefreshLinkToolAsync(force: false, cancellation).ConfigureAwait(false);
        LinkInfo info;
        try
        {
            info = await CheckWithUpdateAsync(parsed, cancellation).ConfigureAwait(false);
        }
        catch (ClipperException ex) when (ex.Code is ErrorCodes.LinkPlaylist or ErrorCodes.LinkLive or ErrorCodes.LinkProtected
                                              or ErrorCodes.LinkUnavailable or ErrorCodes.LinkUnsupportedSite or ErrorCodes.LinkInvalid)
        {
            Log(DiagnosticLevels.Info, ex.Code, ex.Args, ex.Detail);
            return new LinkCheckDto(parsed, false, ex.Code, null, null, site, null, null);
        }
        lock (_acquisitionSync)
        {
            if (_linkChecks.Count > 64) _linkChecks.Clear();
            _linkChecks[parsed] = info;
        }
        return new LinkCheckDto(parsed, true, null, info.Title, info.Uploader, info.Site, info.DurationMs, info.AudioBytesEstimate);
    }

    async Task<LinkInfo> CheckWithUpdateAsync(string url, CancellationToken cancellation)
    {
        try { return await _links.CheckAsync(url, cancellation).ConfigureAwait(false); }
        catch (ClipperException ex) when (ex.Code is ErrorCodes.LinkCheckFailed or ErrorCodes.LinkUnavailable)
        {
            // A link that fails may need a newer yt-dlp (D77): update once and read it again.
            if (!await RefreshLinkToolAsync(force: true, cancellation).ConfigureAwait(false)) throw;
            return await _links.CheckAsync(url, cancellation).ConfigureAwait(false);
        }
    }

    /// <summary>Updates yt-dlp at most once a day, or after a failure at most once an hour (D77).
    /// True when an update ran and changed it. One refresh runs at a time and nobody waits for it;
    /// the time is stored only when an update really ran. A failed update is recorded, never fatal.</summary>
    async Task<bool> RefreshLinkToolAsync(bool force, CancellationToken cancellation)
    {
        if (!await _linkToolRefresh.WaitAsync(0, cancellation).ConfigureAwait(false)) return false;
        try
        {
            var last = _app.Get(AppStore.KeyLinkToolChecked) is { } text && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : (DateTimeOffset?)null;
            var now = _time.GetUtcNow();
            if (last is not null && now - last < (force ? LinkToolAfterFailure : LinkToolDaily)) return false;
            bool? changed;
            try { changed = await _links.UpdateAsync(cancellation).ConfigureAwait(false); }
            catch (ClipperException ex)
            {
                _app.Set((AppStore.KeyLinkToolChecked, now.ToString("O", CultureInfo.InvariantCulture)));
                SafeLog(DiagnosticLevels.Warning, EventCodes.LinkToolUpdateFailed, ex.Args, ex.Detail);
                return false;
            }
            // Skipped because a yt-dlp was running: try again at the next use.
            if (changed is null) return false;
            _app.Set((AppStore.KeyLinkToolChecked, now.ToString("O", CultureInfo.InvariantCulture)));
            if (changed == true) SafeLog(DiagnosticLevels.Info, EventCodes.LinkToolUpdated);
            return changed == true;
        }
        finally
        {
            _linkToolRefresh.Release();
        }
    }

    // ------------------------------------------------------------------ changing

    /// <summary>Removes a source (D80, point 8). Its audio copies are moved aside first: if one is in
    /// use, nothing is removed (<see cref="ErrorCodes.SourceRemoveBlocked"/>). Then its rows go, and
    /// the copies go to the Recycle Bin, or are deleted when they do not fit there, since the
    /// originals are never touched and can be added again.</summary>
    public ProjectSourcesDto RemoveSource(Guid projectId, Guid sourceId)
    {
        CancelJobOf(projectId, sourceId, null);
        CancelPreparationOf((projectId, sourceId));
        lock (_sync) CancelExtractionOf(projectId, sourceId, ProjectFolder(projectId));
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var data = ProjectStore.ReadSources(folder);
            var source = data.Sources.FirstOrDefault(s => s.Id == sourceId) ?? throw new ClipperException(ErrorCodes.SourceNotFound, sourceId.ToString("D"));
            var items = data.ItemsOf(sourceId).ToList();
            WaitForDecodes();
            var aside = MoveAudioAside(folder, items.Where(i => i.AudioFile is not null).ToList(), source.Name);
            try
            {
                ProjectStore.DeleteSource(folder, sourceId);
            }
            catch (ClipperException)
            {
                // Review of S9: rows that could not be deleted keep their copies, which go back where they were.
                if (aside is not null)
                    try { ReturnReferencedCopies(folder, aside); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ClipperException)
                    {
                        SafeLog(DiagnosticLevels.Error, EventCodes.ProjectLeftover, ClipperException.Arg("path", aside), ex.Message);
                    }
                throw;
            }
            ProjectStore.WriteSetting(folder, RemovedFilesKey(sourceId), null);
            // Files hidden as duplicates of this source's audio elsewhere are now the only copy: they go on.
            var removedIds = items.Select(i => i.Id.ToString("D")).ToHashSet();
            foreach (var orphan in data.Items.Where(i => i.SourceId != sourceId && i.State == SourceItemState.Duplicate
                         && i.ErrorArgs?.GetValueOrDefault("twin") is { } twin && removedIds.Contains(twin)))
                ProjectStore.UpdateItem(folder, orphan with { State = SourceItemState.Waiting, ErrorCode = null, ErrorArgs = null, OriginalSha256 = null, OriginalSize = null });
            if (aside is not null) RecycleAside(aside);
            lock (_acquisitionSync) foreach (var item in items) { _progress.Remove(item.Id); _retryAfter.Remove(item.Id); }
            if (source.Kind == SourceKind.File) DropUpload(folder, source.Origin);
            Log(DiagnosticLevels.Info, EventCodes.SourceRemoved, ClipperException.Arg("name", source.Name));
            // Its phrases, references and answers went with its files (D87 point 9); its clips too (S5),
            // so their masters go.
            SweepMasters(folder);
            InvalidateRecognition();
            RaiseSources(projectId);
            RaiseVoices(projectId);
            RaiseClips(projectId);
            RaiseExtraction(projectId);
            var dto = SourcesDto(projectId, folder, ProjectStore.ReadSources(folder));
            if (source.Kind == SourceKind.Folder) Task.Run(RefreshWatch);
            KickAcquisition();
            // A queue waiting for this source's files stops waiting (review 20).
            KickExtraction();
            return dto;
        }
    }

    /// <summary>Moves a source's copies into a folder of their own inside the project. If one cannot
    /// be moved (an open preview, another program), the ones already moved go back and the removal is
    /// refused, so a row never loses its file and no file loses its row.</summary>
    string? MoveAudioAside(string projectFolder, IReadOnlyList<SourceItemRecord> items, string sourceName)
    {
        if (items.Count == 0) return null;
        var safe = ProjectName.ToFolderName(sourceName.Trim().Length == 0 ? "source" : sourceName.Trim());
        var aside = Path.Combine(projectFolder, ".removed-" + safe[..Math.Min(40, safe.Length)].TrimEnd(' ', '.') + "-" + Guid.NewGuid().ToString("N")[..8]);
        var moved = new List<(string From, string To)>();
        try
        {
            Directory.CreateDirectory(aside);
            foreach (var item in items)
            {
                var audio = AudioPath(projectFolder, item.AudioFile!);
                foreach (var file in new[] { audio, Path.ChangeExtension(audio, ".peaks") })
                {
                    if (!File.Exists(file)) continue;
                    var to = Path.Combine(aside, Path.GetFileName(file));
                    File.Move(file, to);
                    moved.Add((file, to));
                }
            }
            return aside;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            foreach (var (from, to) in Enumerable.Reverse(moved))
            {
                try { File.Move(to, from); }
                catch (Exception undo) when (undo is IOException or UnauthorizedAccessException)
                {
                    SafeLog(DiagnosticLevels.Error, EventCodes.ProjectLeftover, ClipperException.Arg("path", to), undo.Message);
                }
            }
            try { if (Directory.Exists(aside) && !Directory.EnumerateFileSystemEntries(aside).Any()) Directory.Delete(aside); }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
            throw new ClipperException(ErrorCodes.SourceRemoveBlocked, $"{sourceName}: {ex.Message}", ClipperException.Arg("name", sourceName), ex);
        }
    }

    void RecycleAside(string aside)
    {
        try
        {
            var bytes = Directory.EnumerateFiles(aside).Sum(f => new FileInfo(f).Length);
            if (!_recycleBin.Check(aside, bytes).Fits) Directory.Delete(aside, recursive: true);
            else
                try { _recycleBin.Recycle(aside); }
                // S9: the shell would have deleted them permanently: they are Clipper's own copies, deleted as when they do not fit.
                catch (ClipperException ex) when (ex.Code == ErrorCodes.RecycleBinUnavailable) { Directory.Delete(aside, recursive: true); }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ClipperException)
        {
            SafeLog(DiagnosticLevels.Warning, EventCodes.ProjectLeftover, ClipperException.Arg("path", aside), ex.Message);
        }
    }

    /// <summary>Starts again the files of a source that failed (a link that could not be downloaded,
    /// an original that was not reachable), and copies again a file whose copy was deleted outside
    /// Clipper.</summary>
    public ProjectSourcesDto RetrySource(Guid projectId, Guid sourceId)
    {
        ProjectSourcesDto dto;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var data = ProjectStore.ReadSources(folder);
            if (data.Sources.All(s => s.Id != sourceId)) throw new ClipperException(ErrorCodes.SourceNotFound, sourceId.ToString("D"));
            foreach (var item in Visible(data, sourceId))
            {
                var lost = item.AudioFile is not null && !File.Exists(AudioPath(folder, item.AudioFile));
                if (item.State != SourceItemState.Failed && !lost) continue;
                ProjectStore.UpdateItem(folder, lost
                    ? item with { State = SourceItemState.Waiting, ErrorCode = null, ErrorArgs = null, AudioFile = null, AudioSha256 = null, AudioBytes = null }
                    : item with { State = SourceItemState.Waiting, ErrorCode = null, ErrorArgs = null });
                lock (_acquisitionSync) _retryAfter.Remove(item.Id);
            }
            // S4: a failed preparation is queued again too.
            RetryPreparation(folder, sourceId);
            InvalidateRecognition();
            RaiseSources(projectId);
            dto = SourcesDto(projectId, folder, ProjectStore.ReadSources(folder));
        }
        KickAcquisition();
        KickPreparation();
        return dto;
    }

    /// <summary>A hand choice of language (D18, D80 point 5), for a source or one of its files; null
    /// goes back to the detected language. A copied file waiting for detection becomes ready.</summary>
    public ProjectSourcesDto SetSourceLanguage(Guid projectId, Guid sourceId, SourceLanguageRequest request)
    {
        if (request.Language is not null && !SourceLanguages.IsSupported(request.Language))
            throw new ClipperException(ErrorCodes.SourceLanguageUnsupported, request.Language, ClipperException.Arg("language", request.Language));
        ProjectSourcesDto dto;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var data = ProjectStore.ReadSources(folder);
            var source = data.Sources.FirstOrDefault(s => s.Id == sourceId) ?? throw new ClipperException(ErrorCodes.SourceNotFound, sourceId.ToString("D"));
            if (request.ItemId is { } itemId)
            {
                if (Visible(data, sourceId).All(i => i.Id != itemId)) throw new ClipperException(ErrorCodes.SourceNotFound, itemId.ToString("D"));
                ProjectStore.SetItemLanguage(folder, itemId, request.Language);
            }
            else ProjectStore.SetSourceLanguage(folder, sourceId, request.Language);
            data = ProjectStore.ReadSources(folder);
            source = data.Sources.First(s => s.Id == sourceId);
            foreach (var item in Visible(data, sourceId).Where(i => i.Copied && i.State is SourceItemState.WaitingForModels or SourceItemState.Ready))
            {
                var hasLanguage = (item.ManualLanguage ?? source.ManualLanguage ?? item.DetectedLanguage) is not null;
                var state = hasLanguage ? SourceItemState.Ready : SourceItemState.WaitingForModels;
                if (state != item.State) ProjectStore.UpdateItem(folder, item with { State = state });
            }
            Log(DiagnosticLevels.Info, EventCodes.SourceLanguageChosen, new Dictionary<string, string> { ["language"] = request.Language ?? "detected", ["source"] = source.Name });
            // S4: another language means transcribing again (D87 point 1).
            CancelStalePreparation(projectId, folder);
            InvalidateRecognition();
            RaiseSources(projectId);
            dto = SourcesDto(projectId, folder, ProjectStore.ReadSources(folder));
        }
        KickAcquisition();
        KickPreparation();
        return dto;
    }

    /// <summary>A range inside a single file or a link (43 A); null start and end mean the whole content.</summary>
    public ProjectSourcesDto SetSourceRange(Guid projectId, Guid sourceId, SourceRangeRequest request)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var data = ProjectStore.ReadSources(folder);
            var source = data.Sources.FirstOrDefault(s => s.Id == sourceId) ?? throw new ClipperException(ErrorCodes.SourceNotFound, sourceId.ToString("D"));
            if (source.Kind == SourceKind.Folder) throw new ClipperException(ErrorCodes.SourceRangeNotAllowed, source.Name);
            var item = data.ItemsOf(sourceId).FirstOrDefault();
            if (request.StartMs is null && request.EndMs is null) ProjectStore.SetRange(folder, sourceId, null, null);
            else
            {
                var duration = item?.DurationMs ?? throw new ClipperException(ErrorCodes.SourceRangeInvalid, "the file is not copied yet");
                var start = request.StartMs ?? 0;
                var end = request.EndMs ?? duration;
                if (start < 0 || end > duration || end - start < MinRangeMs)
                    throw new ClipperException(ErrorCodes.SourceRangeInvalid, $"{start}-{end} of {duration}",
                        new Dictionary<string, string> { ["start"] = start.ToString(CultureInfo.InvariantCulture), ["end"] = end.ToString(CultureInfo.InvariantCulture) });
                if (start == 0 && end == duration) ProjectStore.SetRange(folder, sourceId, null, null);
                else ProjectStore.SetRange(folder, sourceId, start, end);
            }
            // S4: a file with another range is prepared again (D87 point 2).
            CancelStalePreparation(projectId, folder);
            InvalidateRecognition();
            KickPreparation();
            RaiseSources(projectId);
            RaiseVoices(projectId);
            return SourcesDto(projectId, folder, ProjectStore.ReadSources(folder));
        }
    }

    /// <summary>The loudness of a copied file, in <paramref name="bins"/> values between 0 and 1.</summary>
    public WaveformDto GetWaveform(Guid projectId, Guid itemId, int bins)
    {
        string peaksPath;
        long duration;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var item = ProjectStore.ReadSources(folder).Items.FirstOrDefault(i => i.Id == itemId)
                ?? throw new ClipperException(ErrorCodes.SourceNotFound, itemId.ToString("D"));
            if (item.AudioFile is null || item.DurationMs is null) throw new ClipperException(ErrorCodes.SourceNotFound, $"{itemId:D} is not copied yet");
            peaksPath = Path.ChangeExtension(AudioPath(folder, item.AudioFile), ".peaks");
            duration = item.DurationMs.Value;
        }
        bins = Math.Clamp(bins, 50, 4000);
        byte[] peaks;
        try { peaks = File.ReadAllBytes(peaksPath); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { peaks = []; }
        var values = new float[peaks.Length == 0 ? 0 : bins];
        if (peaks.Length > 0)
        {
            var max = Math.Max((byte)1, peaks.Max());
            for (var bin = 0; bin < bins; bin++)
            {
                var from = (int)((long)bin * peaks.Length / bins);
                var to = Math.Max(from + 1, (int)((long)(bin + 1) * peaks.Length / bins));
                byte top = 0;
                for (var i = from; i < to && i < peaks.Length; i++) if (peaks[i] > top) top = peaks[i];
                values[bin] = top / (float)max;
            }
        }
        return new WaveformDto(duration, values);
    }

    /// <summary>The longest piece of audio one request decodes; a longer preview asks for the next.</summary>
    public const long AudioPieceMaxMs = 30_000;

    /// <summary>The longest cleaned piece one request gives: a cleaned clip's context and draft are heard in one piece, so no seam
    /// between two cleanings is heard (the clip with 30 s of context on each side fits).</summary>
    public const long CleanPieceMaxMs = 120_000;

    /// <summary>A piece of a copied file to listen to: <paramref name="lengthMs"/> from
    /// <paramref name="startMs"/>, decoded exactly by FFmpeg as 48 kHz mono 16-bit samples (empty at the
    /// end of the file). The S3 preview and the S4 samples play these, so what is heard is what the
    /// times say; no audio file is written (D87 point 12). With <paramref name="clean"/>, the piece is cleaned as a save cleans a
    /// clip (§13), and with <paramref name="echo"/> it loses the room's echo while the option is on: the Library's editor hears a clip's
    /// context and draft as the clip will be saved.</summary>
    public async Task<byte[]> GetAudioAsync(Guid projectId, Guid itemId, long startMs, long lengthMs, CancellationToken cancellation, bool clean = false, bool echo = false)
    {
        // D318: a cleaned clip is saved without its echo too while the option is on; one that is not cleaned asks for it.
        echo = (clean || echo) && EchoNow();
        if (startMs < 0 || lengthMs <= 0) throw new ClipperException(ErrorCodes.InvalidRequest, $"piece {startMs} + {lengthMs} ms");
        string flac;
        long length;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var item = ProjectStore.ReadSources(folder).Items.FirstOrDefault(i => i.Id == itemId)
                ?? throw new ClipperException(ErrorCodes.SourceNotFound, itemId.ToString("D"));
            if (item.AudioFile is null || item.DurationMs is null) throw new ClipperException(ErrorCodes.SourceNotFound, $"{itemId:D} is not copied yet");
            if (!_media.Ready) throw new ClipperException(ErrorCodes.SourceToolsMissing, "FFmpeg is not installed");
            flac = AudioPath(folder, item.AudioFile);
            length = Math.Min(Math.Min(lengthMs, clean || echo ? CleanPieceMaxMs : AudioPieceMaxMs), item.DurationMs.Value - startMs);
            if (length <= 0) return [];
            // The same audio work a save needs (models.not_ready otherwise, as a save says).
            if ((clean || echo) && !_clipAudio.Ready) throw new ClipperException(ErrorCodes.ModelsNotReady, "the audio work is not ready");
            // Counted inside the lock, so a removal, rename, delete or library move, which waits for the
            // running pieces inside it, never meets a piece starting after its wait (review 3).
            lock (_decodeSync) _decodes++;
        }
        try
        {
            return clean || echo ? await CleanedPieceAsync(flac, startMs, length, clean, echo, cancellation).ConfigureAwait(false)
                : await _media.DecodeAsync(flac, startMs, length, cancellation).ConfigureAwait(false);
        }
        finally
        {
            lock (_decodeSync)
            {
                _decodes--;
                Monitor.PulseAll(_decodeSync);
            }
        }
    }

    readonly object _decodeSync = new();
    int _decodes;

    /// <summary>Waits, inside the Engine's lock, for the pieces FFmpeg is decoding: FFmpeg holds the copy
    /// open while it reads (well under a second), and a moved or recycled copy would fail. After 3 s
    /// it goes on and the move reports what is in use, as before. The automatic pass measures a whole file at a time (D317):
    /// its step is stopped, and done again after.</summary>
    void WaitForDecodes()
    {
        CancellationTokenSource? composing;
        lock (_extractSync) composing = _composeJob;
        // Its own thread: what follows the step must not go on inside this lock.
        try { _ = composing?.CancelAsync(); }
        catch (ObjectDisposedException) { }
        var until = Environment.TickCount64 + 3000;
        lock (_decodeSync)
            while (_decodes > 0 && Environment.TickCount64 < until)
                Monitor.Wait(_decodeSync, (int)Math.Max(1, until - Environment.TickCount64));
    }

    // ------------------------------------------------------------------ the open project

    /// <summary>Only the open project is acquired and watched (D40, D78).</summary>
    void SetOpenProject(Guid? projectId)
    {
        Guid? previous;
        lock (_acquisitionSync)
        {
            previous = _openProject;
            _openProject = projectId;
            _blocking = null;
        }
        if (previous != projectId)
            Raise(HostEventKinds.ProjectOpenChanged, new Dictionary<string, string> { ["project"] = projectId?.ToString("D") ?? "" });
        if (previous is not null && previous != projectId)
        {
            CancelJobOf(null, null, null);
            CancelPreparationOf(null);
            CancelExtraction();
            CancelStyle(wait: false);
        }
        RefreshWatch();
        KickAcquisition();
        KickPreparation();
        // D234: the open project's phrases without a style get one in the background.
        KickStyle();
        // S5 (D40, D98): the open project's queue goes on by itself when it was started.
        KickExtraction();
    }

    public void CloseProject(Guid projectId)
    {
        bool open;
        lock (_acquisitionSync) open = _openProject == projectId;
        if (open) SetOpenProject(null);
    }

    /// <summary>Watches the open project's folder sources, and catches up with what changed while it
    /// was closed.</summary>
    void RefreshWatch()
    {
        Guid? project;
        lock (_acquisitionSync) project = _openProject;
        var folders = new Dictionary<Guid, string>();
        if (project is { } id)
        {
            try
            {
                lock (_sync)
                {
                    foreach (var source in ProjectStore.ReadSources(ProjectFolder(id)).Sources.Where(s => s.Kind == SourceKind.Folder))
                        folders[source.Id] = source.Origin;
                }
            }
            catch (ClipperException) { }
        }
        _watch.Set(folders);
        foreach (var sourceId in folders.Keys) _ = Task.Run(() => ScanWatchedFolder(sourceId));
    }

    /// <summary>A watched folder went away or came back. When it comes back, its files that failed
    /// because they could not be reached go on by themselves (D80 point 7).</summary>
    void OnFolderAvailability(Guid sourceId, bool available)
    {
        Guid? project;
        lock (_acquisitionSync) project = _openProject;
        SafeLog(DiagnosticLevels.Info, available ? EventCodes.SourceOriginBack : EventCodes.SourceOriginLost, ClipperException.Arg("source", sourceId.ToString("D")));
        if (project is not { } id) return;
        if (available)
        {
            try
            {
                lock (_sync)
                {
                    var folder = ProjectFolder(id);
                    foreach (var item in ProjectStore.ReadSources(folder).ItemsOf(sourceId)
                                 .Where(i => i.State == SourceItemState.Failed && i.ErrorCode == ErrorCodes.SourceOriginUnavailable))
                        ProjectStore.UpdateItem(folder, item with { State = SourceItemState.Waiting, ErrorCode = null, ErrorArgs = null });
                }
            }
            catch (ClipperException) { }
            KickAcquisition();
        }
        RaiseSources(id);
    }

    /// <summary>Adds the files that appeared in a watched folder once they stopped changing (D78, D80
    /// point 7). Files removed from the folder keep their copy; nothing is deleted on its own. One scan
    /// per folder runs at a time, and the folder is listed outside the Engine's lock.</summary>
    void ScanWatchedFolder(Guid sourceId)
    {
        lock (_acquisitionSync)
        {
            if (!_scanning.Add(sourceId))
            {
                _scanAgain.Add(sourceId);
                return;
            }
        }
        var unsettled = false;
        try { unsettled = ScanOnce(sourceId); }
        catch (Exception ex)
        {
            SafeLog(DiagnosticLevels.Warning, ErrorCodes.Unexpected, ClipperException.Arg("source", sourceId.ToString("D")), ex.ToString());
        }
        bool again;
        lock (_acquisitionSync)
        {
            _scanning.Remove(sourceId);
            again = _scanAgain.Remove(sourceId);
            // A file still being written is looked at again once it may have settled; one wait per folder.
            if (!again && unsettled && !_scanLater.Add(sourceId)) unsettled = false;
        }
        if (again) _ = Task.Run(() => ScanWatchedFolder(sourceId));
        else if (unsettled)
            _ = Task.Delay(_watchSettle + TimeSpan.FromMilliseconds(100)).ContinueWith(_ =>
            {
                lock (_acquisitionSync) _scanLater.Remove(sourceId);
                ScanWatchedFolder(sourceId);
            }, TaskScheduler.Default);
    }

    /// <summary>One scan; true when a new file has not settled yet.</summary>
    bool ScanOnce(Guid sourceId)
    {
        Guid? project;
        lock (_acquisitionSync) project = _openProject;
        if (project is not { } projectId) return false;
        string origin;
        lock (_sync)
        {
            var data = ProjectStore.ReadSources(ProjectFolder(projectId));
            var source = data.Sources.FirstOrDefault(s => s.Id == sourceId && s.Kind == SourceKind.Folder);
            if (source is null) return false;
            origin = source.Origin;
        }
        if (!Directory.Exists(origin)) return false;
        IReadOnlyList<string> files;
        try { files = MediaFiles.Enumerate(origin, LibrarySkip(origin)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
        // D235: only a folder that was listed says which files left it.
        MarkGone(projectId, sourceId, origin, files);
        var unsettled = false;
        var candidates = new List<string>();
        HashSet<string> known;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var data = ProjectStore.ReadSources(folder);
            known = data.ItemsOf(sourceId).Select(i => i.RelativePath).Where(p => p is not null).ToHashSet(StringComparer.OrdinalIgnoreCase)!;
            known.UnionWith(RemovedStillThere(folder, sourceId, origin, files));
        }
        foreach (var file in files)
        {
            if (known.Contains(Path.GetRelativePath(origin, file))) continue;
            if (Settled(file)) candidates.Add(file);
            else unsettled = true;
        }
        if (candidates.Count == 0) return unsettled;
        var added = new List<SourceItemRecord>();
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var data = ProjectStore.ReadSources(folder);
            if (data.Sources.All(s => s.Id != sourceId)) return false;
            known = data.ItemsOf(sourceId).Select(i => i.RelativePath).Where(p => p is not null).ToHashSet(StringComparer.OrdinalIgnoreCase)!;
            known.UnionWith(RemovedFiles(folder, sourceId));
            var position = data.ItemsOf(sourceId).Select(i => i.Position).DefaultIfEmpty(-1).Max() + 1;
            var now = _time.GetUtcNow();
            foreach (var file in candidates)
            {
                var relative = Path.GetRelativePath(origin, file);
                if (!known.Add(relative)) continue;
                added.Add(new SourceItemRecord(Guid.NewGuid(), sourceId, Path.GetFileName(file), relative, position++, now, AddedByWatch: true));
            }
            if (added.Count > 0) ProjectStore.AddItems(folder, added);
        }
        lock (_acquisitionSync) foreach (var file in candidates) _settling.Remove(file);
        if (added.Count > 0)
        {
            foreach (var item in added) SafeLog(DiagnosticLevels.Info, EventCodes.SourceItemWatched, new Dictionary<string, string> { ["source"] = sourceId.ToString("D"), ["name"] = item.Name });
            RaiseSources(projectId);
            KickAcquisition();
        }
        return unsettled;
    }

    /// <summary>A new file counts once its size and time stayed the same for the settle time and it
    /// can be opened for reading, so a file still being copied is never taken half-written.</summary>
    bool Settled(string file)
    {
        FileInfo info;
        try { info = new FileInfo(file); info.Refresh(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
        if (!info.Exists) return false;
        lock (_acquisitionSync)
        {
            var ticks = Environment.TickCount64;
            if (!_settling.TryGetValue(file, out var seen) || seen.Size != info.Length || seen.Write != info.LastWriteTimeUtc)
            {
                _settling[file] = (info.Length, info.LastWriteTimeUtc, ticks);
                return false;
            }
            if (ticks - seen.SeenTicks < (long)_watchSettle.TotalMilliseconds) return false;
        }
        return FileIsFree(file);
    }

    /// <summary>The file opens for reading while denying writers: nobody is writing it right now.</summary>
    static bool FileIsFree(string file)
    {
        try
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    // ------------------------------------------------------------------ acquisition

    sealed record Job(Guid ProjectId, Guid SourceId, Guid ItemId);

    /// <summary>A file still being written by another program: it waits a moment and is tried again.</summary>
    sealed class FileBusyException(string path) : Exception(path);

    void KickAcquisition()
    {
        // Provisioning can end before the sources part of the constructor has run.
        if (_media is null || _watch is null) return;
        lock (_acquisitionSync)
        {
            if (_working)
            {
                _workAgain = true;
                return;
            }
            _working = true;
            _workAgain = false;
        }
        _ = Task.Run(WorkAsync);
    }

    void KickLater(TimeSpan delay) => _ = Task.Delay(delay).ContinueWith(_ => KickAcquisition(), TaskScheduler.Default);

    /// <summary>The worker: one file at a time, until nothing is left. Nothing that happens inside
    /// it can leave it stopped: any failure ends this run, and another run is scheduled.</summary>
    async Task WorkAsync()
    {
        try
        {
            while (true)
            {
                Job? job;
                try { job = NextJob(); }
                catch (Exception ex)
                {
                    SafeLog(DiagnosticLevels.Error, ex is ClipperException typed ? typed.Code : ErrorCodes.Unexpected, null, ex.ToString());
                    lock (_acquisitionSync) _working = false;
                    KickLater(_diskRetry);
                    return;
                }
                if (job is null)
                {
                    lock (_acquisitionSync)
                    {
                        if (_workAgain)
                        {
                            _workAgain = false;
                            continue;
                        }
                        _working = false;
                        return;
                    }
                }
                await RunJobAsync(job).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            lock (_acquisitionSync) _working = false;
            KickLater(_diskRetry);
            SafeLog(DiagnosticLevels.Error, ErrorCodes.Unexpected, null, ex.ToString());
        }
    }

    Job? NextJob()
    {
        Guid? project;
        lock (_acquisitionSync)
        {
            project = _openProject;
            if (_blocking is not null && _time.GetUtcNow() < _blockedUntil) return null;
        }
        if (project is not { } projectId || !_media.Ready) return null;
        lock (_sync)
        {
            var projectFolder = ProjectFolder(projectId);
            // M2 (178 B): nothing is copied while the project's work is paused.
            if (WorkPaused(projectFolder)) return null;
            var data = ProjectStore.ReadSources(projectFolder);
            var now = Environment.TickCount64;
            foreach (var source in data.Sources)
            foreach (var item in Visible(data, source.Id))
            {
                var pending = item.State is SourceItemState.Waiting or SourceItemState.Downloading or SourceItemState.Copying
                    or SourceItemState.DetectingLanguage
                    || (item.State == SourceItemState.WaitingForModels && _language.Ready);
                if (!pending) continue;
                lock (_acquisitionSync) if (_retryAfter.TryGetValue(item.Id, out var until) && until > now) continue;
                if (!item.Copied && source.Kind == SourceKind.Link && !_links.Ready) continue;
                // A watched folder that cannot be reached: its files wait for it instead of failing.
                if (!item.Copied && source.Kind == SourceKind.Folder && !_watch.IsAvailable(source.Id)) continue;
                return new Job(projectId, source.Id, item.Id);
            }
        }
        return null;
    }

    async Task RunJobAsync(Job job)
    {
        using var stop = new CancellationTokenSource();
        lock (_acquisitionSync)
        {
            _currentJob = stop;
            _currentProject = job.ProjectId;
            _currentItem = job.ItemId;
            _currentSource = job.SourceId;
        }
        var work = Path.Combine(_workFolder, job.ItemId.ToString("N"));
        try
        {
            if (Directory.Exists(work)) Directory.Delete(work, recursive: true);
            Directory.CreateDirectory(work);
            var (_, item) = Current(job);
            var placed = item.Copied ? item : await AcquireAsync(job, work, stop.Token).ConfigureAwait(false);
            if (placed is not null && placed.State != SourceItemState.Ready)
                await DetectPlacedLanguageAsync(job, work, stop.Token).ConfigureAwait(false);
            lock (_acquisitionSync)
            {
                if (_blocking?.Code == ErrorCodes.SourceDiskFull) _blocking = null;
                _retryAfter.Remove(job.ItemId);
            }
        }
        catch (OperationCanceledException)
        {
            // Removed, or the project closed: it starts again from the beginning when it is next open.
            UpdateIfPresent(job, i => i.State is SourceItemState.Downloading or SourceItemState.Copying ? i with { State = SourceItemState.Waiting } : i);
        }
        catch (FileBusyException)
        {
            UpdateIfPresent(job, i => i with { State = SourceItemState.Waiting });
            Backoff(job, _busyBackoff);
            KickLater(_busyBackoff);
        }
        catch (Exception ex) when (IsDiskFull(ex))
        {
            // A full disk (the library's or the application data's) is a page condition, retried by itself.
            var drive = Folders.VolumeLabel(SafeProjectFolder(job.ProjectId) ?? _workFolder);
            // The file is back to waiting before the banner shows, so the page never shows both a
            // banner and a file still «Copiando».
            UpdateIfPresent(job, i => i with { State = i.Copied ? i.State : SourceItemState.Waiting });
            lock (_acquisitionSync)
            {
                _blocking = (ErrorCodes.SourceDiskFull, ClipperException.Arg("drive", drive));
                _blockedUntil = _time.GetUtcNow() + _diskRetry;
            }
            KickLater(_diskRetry);
            SafeLog(DiagnosticLevels.Error, ErrorCodes.SourceDiskFull, ClipperException.Arg("drive", drive), ex.ToString());
            RaiseSources(job.ProjectId);
        }
        catch (Exception ex)
        {
            var code = ex is ClipperException typed ? typed.Code : ex is IOException or UnauthorizedAccessException ? ErrorCodes.SourceCopyFailed : ErrorCodes.Unexpected;
            var args = ex is ClipperException { Args.Count: > 0 } withArgs ? withArgs.Args : null;
            // The failure is stored on the file; if even that fails, the file is not picked again for a while.
            Backoff(job, _failureBackoff);
            UpdateIfPresent(job, i => i with { State = SourceItemState.Failed, ErrorCode = code, ErrorArgs = args });
            SafeLog(DiagnosticLevels.Error, code, args, ex.ToString());
        }
        finally
        {
            lock (_acquisitionSync)
            {
                _currentJob = null;
                _currentProject = null;
                _currentItem = null;
                _currentSource = null;
                _progress.Remove(job.ItemId);
            }
            try { if (Directory.Exists(work)) Directory.Delete(work, recursive: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            RaiseSources(job.ProjectId);
            // S4: a file that became ready is prepared next.
            KickPreparation();
        }
    }

    void Backoff(Job job, TimeSpan delay)
    {
        lock (_acquisitionSync) _retryAfter[job.ItemId] = Environment.TickCount64 + (long)delay.TotalMilliseconds;
    }

    /// <summary>A full disk, however it shows: a typed error, Windows' «disk full», or SQLite's.</summary>
    static bool IsDiskFull(Exception ex) => ex switch
    {
        ClipperException { Code: ErrorCodes.SourceDiskFull } => true,
        ClipperException { Code: ErrorCodes.StorageFailed } storage => storage.Detail?.Contains("full", StringComparison.OrdinalIgnoreCase) == true,
        // ENOSPC, which .NET gives as the error itself on Linux.
        IOException { HResult: 28 } when !OperatingSystem.IsWindows() => true,
        IOException io => (io.HResult & 0xFFFF) is 0x70 or 0x27,
        _ => ex.InnerException is { } inner && IsDiskFull(inner),
    };

    string? SafeProjectFolder(Guid projectId)
    {
        try { lock (_sync) return ProjectFolder(projectId); }
        catch (ClipperException) { return null; }
    }

    /// <summary>The source and file as they are now; a file removed meanwhile cancels its job.</summary>
    (SourceRecord Source, SourceItemRecord Item) Current(Job job)
    {
        lock (_sync)
        {
            var data = ProjectStore.ReadSources(ProjectFolder(job.ProjectId));
            var source = data.Sources.FirstOrDefault(s => s.Id == job.SourceId);
            var item = data.Items.FirstOrDefault(i => i.Id == job.ItemId);
            if (source is null || item is null) throw new OperationCanceledException();
            return (source, item);
        }
    }

    /// <summary>Changes the worker's columns on the row as it is now, so a hand choice or a rename
    /// made meanwhile is kept; a file removed meanwhile cancels its job.</summary>
    SourceItemRecord Change(Job job, Func<SourceItemRecord, SourceItemRecord> change)
    {
        SourceItemRecord changed;
        lock (_sync)
        {
            var folder = ProjectFolder(job.ProjectId);
            var current = ProjectStore.ReadSources(folder).Items.FirstOrDefault(i => i.Id == job.ItemId) ?? throw new OperationCanceledException();
            changed = change(current);
            ProjectStore.UpdateItem(folder, changed);
        }
        RaiseSources(job.ProjectId);
        return changed;
    }

    void UpdateIfPresent(Job job, Func<SourceItemRecord, SourceItemRecord> change)
    {
        try
        {
            lock (_sync)
            {
                var folder = ProjectFolder(job.ProjectId);
                if (ProjectStore.ReadSources(folder).Items.FirstOrDefault(i => i.Id == job.ItemId) is { } current)
                    ProjectStore.UpdateItem(folder, change(current));
            }
        }
        catch (Exception ex) when (ex is ClipperException or IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Downloads (links) and copies one file. Returns the placed file, or null when it was
    /// dropped as a duplicate or removed meanwhile.</summary>
    async Task<SourceItemRecord?> AcquireAsync(Job job, string work, CancellationToken stop)
    {
        var (source, item) = Current(job);
        string input;
        // S9 (D129): the audio track copied; links keep the video's main audio (D131 point 10).
        var track = 0;
        if (source.Kind == SourceKind.Link)
        {
            if (!_links.Ready) throw new ClipperException(ErrorCodes.SourceToolsMissing, "yt-dlp or Deno is not installed");
            item = Change(job, i => i with { State = SourceItemState.Downloading, ErrorCode = null, ErrorArgs = null });
            await RefreshLinkToolAsync(force: false, stop).ConfigureAwait(false);
            LinkInfo? info;
            lock (_acquisitionSync) _linkChecks.TryGetValue(source.Origin, out info);
            info ??= await CheckWithUpdateAsync(source.Origin, stop).ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(info.Title)) RenameLinkSource(job, info.Title!);
            input = await DownloadWithUpdateAsync(job, work, stop).ConfigureAwait(false);
            item = Change(job, i => i with { State = SourceItemState.Copying });
        }
        else
        {
            input = source.Kind == SourceKind.File ? UploadedOrigin(job, source) : Path.Combine(source.Origin, item.RelativePath ?? item.Name);
            if (!File.Exists(input)) throw new ClipperException(ErrorCodes.SourceOriginUnavailable, input, ClipperException.Arg("path", input));
            // A file still being written (a download, a copy) waits until it is complete.
            if (!FileIsFree(input)) throw new FileBusyException(input);
            item = Change(job, i => i with { State = SourceItemState.Copying, ErrorCode = null, ErrorArgs = null });
            // S9 (D129, D131): the track the source chose; a file of one track has nothing to choose.
            var tracks = await _media.ProbeTracksAsync(input, stop).ConfigureAwait(false);
            var used = tracks.Count > 1 ? AudioTracks.Resolve(tracks, TrackChoice(source)) : null;
            track = used?.Index ?? 0;
            var usedJson = used is null ? null : JsonSerializer.Serialize(used);
            item = Change(job, i => i with { AudioTrack = usedJson });
            // S9: an original already hashed and unchanged since (same size and write time) is not read again, so a retry or
            // a copy interrupted by a restart does not hash a multi-gigabyte file every time.
            var original = new FileInfo(input);
            var (size, mtime) = (original.Length, original.LastWriteTimeUtc.Ticks);
            var sha = item.OriginalSha256 is { } known && item.OriginalSize == size && item.OriginalMtime == mtime
                ? known
                : (await HashFileAsync(input, stop).ConfigureAwait(false)).Sha;
            // The same bytes copied from another track are other audio (D131 point 8).
            if (FindDuplicate(job, original: sha, track: track) is { } twin) return DropDuplicate(job, twin, input, sha, size);
            item = Change(job, i => i with { OriginalSize = size, OriginalSha256 = sha, OriginalMtime = mtime });
        }
        var flac = Path.Combine(work, "audio.flac");
        var copy = await _media.CopyAudioAsync(input, flac, p => Progress(job, p), stop, track).ConfigureAwait(false);
        if (FindDuplicate(job, audio: copy.AudioSha256) is { } same) return DropDuplicate(job, same, input, null, null);

        // The language is detected while the copy is still outside the project, so a rename of the
        // project folder is never blocked by an open file for long (D80 point 5). A hand choice made
        // meanwhile is read now, not from when the job started.
        LanguageDecision? decision = null;
        (source, item) = Current(job);
        if (NeedsDetection(source, item) && _language.Ready)
        {
            item = Change(job, i => i with { State = SourceItemState.DetectingLanguage, DurationMs = copy.DurationMs });
            decision = await DetectAsync(flac, copy.DurationMs, work, stop).ConfigureAwait(false);
        }
        var placed = Place(job, flac, copy, decision);
        if (placed is not null)
        {
            SafeLog(DiagnosticLevels.Info, placed.State == SourceItemState.Ready ? EventCodes.SourceItemReady : EventCodes.SourceLanguageDetected,
                new Dictionary<string, string> { ["source"] = source.Name, ["name"] = placed.Name, ["language"] = placed.DetectedLanguage ?? "" });
        }
        return placed;
    }

    async Task<string> DownloadWithUpdateAsync(Job job, string work, CancellationToken stop)
    {
        var (source, _) = Current(job);
        var target = Path.Combine(work, "download");
        try
        {
            return await _links.DownloadAudioAsync(source.Origin, target, p => Progress(job, p), stop).ConfigureAwait(false);
        }
        catch (ClipperException ex) when (ex.Code == ErrorCodes.LinkDownloadFailed)
        {
            if (!await RefreshLinkToolAsync(force: true, stop).ConfigureAwait(false)) throw;
            if (Directory.Exists(target)) Directory.Delete(target, recursive: true);
            return await _links.DownloadAudioAsync(source.Origin, target, p => Progress(job, p), stop).ConfigureAwait(false);
        }
    }

    static bool NeedsDetection(SourceRecord source, SourceItemRecord item) => item.ManualLanguage is null && source.ManualLanguage is null;

    async Task<LanguageDecision> DetectAsync(string flac, long durationMs, string work, CancellationToken stop)
    {
        var pieces = new List<string>();
        foreach (var (start, index) in LanguageDetection.PieceStarts(durationMs / 1000.0).Select((s, i) => (s, i)))
        {
            var wav = Path.Combine(work, $"piece-{index}.wav");
            await _media.ExtractPieceAsync(flac, start, LanguageDetection.PieceSeconds, wav, stop).ConfigureAwait(false);
            pieces.Add(wav);
        }
        var result = await _language.DetectAsync(pieces, stop).ConfigureAwait(false);
        return LanguageDetection.Decide(result);
    }

    /// <summary>Moves the copy and its loudness into the project's «sources» folder and records it, in
    /// one step of the Engine's lock: a rename or a library move never sees half of it.</summary>
    SourceItemRecord? Place(Job job, string flac, AudioCopy copy, LanguageDecision? decision)
    {
        SourceItemRecord placed;
        lock (_sync)
        {
            var folder = ProjectFolder(job.ProjectId);
            var data = ProjectStore.ReadSources(folder);
            var current = data.Items.FirstOrDefault(i => i.Id == job.ItemId);
            var source = data.Sources.FirstOrDefault(s => s.Id == job.SourceId);
            if (current is null || source is null) return null;
            var relative = SourcesFolder + "/" + copy.AudioSha256 + ".flac";
            var target = AudioPath(folder, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Move(flac, target, overwrite: true);
            File.WriteAllBytes(Path.ChangeExtension(target, ".peaks"), copy.Peaks);
            // Detection that ran is final, even when no piece had speech: the file then shows no
            // language and asks for one (D80 point 5).
            var hasLanguage = (current.ManualLanguage ?? source.ManualLanguage) is not null || decision is not null;
            placed = current with
            {
                AudioSha256 = copy.AudioSha256, AudioFile = relative, DurationMs = copy.DurationMs, AudioBytes = copy.Bytes,
                DetectedLanguage = decision?.Code ?? current.DetectedLanguage, LanguageDoubtful = decision?.Doubtful ?? current.LanguageDoubtful,
                LanguageAgreeing = decision?.Agreeing ?? current.LanguageAgreeing, LanguageCounted = decision?.Counted ?? current.LanguageCounted,
                State = hasLanguage ? SourceItemState.Ready : (_language.Ready ? SourceItemState.DetectingLanguage : SourceItemState.WaitingForModels),
                ErrorCode = null, ErrorArgs = null,
            };
            ProjectStore.UpdateItem(folder, placed);
            // L3.2 (D157): an uploaded original is no longer needed once its copy is in the project.
            if (source.Kind == SourceKind.File && UploadPath(folder, source.Origin) is not null) SweepUploadsQuietly(folder);
        }
        RaiseSources(job.ProjectId);
        return placed;
    }

    /// <summary>The language of a file already in the project, when it was copied before the audio
    /// models were installed (sheet case 4). It works on a copy, resolved now, so the project's file
    /// is not held open while the model runs and a renamed project is found where it is.</summary>
    async Task DetectPlacedLanguageAsync(Job job, string work, CancellationToken stop)
    {
        var (source, item) = Current(job);
        if (!NeedsDetection(source, item))
        {
            UpdateIfPresent(job, i => i with { State = SourceItemState.Ready });
            return;
        }
        if (!_language.Ready)
        {
            UpdateIfPresent(job, i => i with { State = SourceItemState.WaitingForModels });
            return;
        }
        var local = Path.Combine(work, "audio.flac");
        lock (_sync) File.Copy(AudioPath(ProjectFolder(job.ProjectId), item.AudioFile!), local, overwrite: true);
        Change(job, i => i with { State = SourceItemState.DetectingLanguage });
        var decision = await DetectAsync(local, item.DurationMs ?? 0, work, stop).ConfigureAwait(false);
        // A hand choice made while it ran wins: the detection is kept, the state follows the choice.
        Change(job, i => i with
        {
            DetectedLanguage = decision.Code, LanguageDoubtful = decision.Doubtful, LanguageAgreeing = decision.Agreeing,
            LanguageCounted = decision.Counted, State = SourceItemState.Ready,
        });
        SafeLog(DiagnosticLevels.Info, EventCodes.SourceLanguageDetected, new Dictionary<string, string> { ["name"] = item.Name, ["language"] = decision.Code ?? "" });
    }

    SourceItemRecord? FindDuplicate(Job job, string? original = null, string? audio = null, int track = 0)
    {
        lock (_sync)
        {
            var data = ProjectStore.ReadSources(ProjectFolder(job.ProjectId));
            return data.Items.FirstOrDefault(i => i.Id != job.ItemId && i.State != SourceItemState.Duplicate
                && ((original is not null && i.OriginalSha256 == original && TrackUsed(i)?.Index is var index && (index ?? 0) == track)
                    || (audio is not null && i.AudioSha256 == audio)));
        }
    }

    /// <summary>S9: the track a source chose (D129), or null for the first track, as before S9.</summary>
    static SourceTrackChoice? TrackChoice(SourceRecord source)
    {
        if (source.AudioTrack is null) return null;
        try { return JsonSerializer.Deserialize<SourceTrackChoice>(source.AudioTrack); }
        catch (JsonException) { return null; }
    }

    /// <summary>S9: the track a file was copied from, when it brought several.</summary>
    static AudioTrackUsedDto? TrackUsed(SourceItemRecord item)
    {
        if (item.AudioTrack is null) return null;
        try { return JsonSerializer.Deserialize<AudioTrackUsedDto>(item.AudioTrack); }
        catch (JsonException) { return null; }
    }

    /// <summary>The same audio is never added twice (D80 point 3). Inside one watched folder, a file
    /// moved or renamed keeps its row under its new name. A folder's other duplicates stay as hidden
    /// rows that point to their twin, so watching never adds them again; a file or link source that
    /// repeats audio is dropped. The user is told where the audio already is (sheet case 3).</summary>
    SourceItemRecord? DropDuplicate(Job job, SourceItemRecord twinSnapshot, string input, string? sha, long? size)
    {
        Dictionary<string, string>? told = null;
        lock (_sync)
        {
            var folder = ProjectFolder(job.ProjectId);
            var data = ProjectStore.ReadSources(folder);
            var source = data.Sources.FirstOrDefault(s => s.Id == job.SourceId);
            var item = data.Items.FirstOrDefault(i => i.Id == job.ItemId);
            var twin = data.Items.FirstOrDefault(i => i.Id == twinSnapshot.Id);
            if (source is null || item is null || twin is null) return null;
            var twinSource = data.Sources.FirstOrDefault(s => s.Id == twin.SourceId);
            var moved = source.Kind == SourceKind.Folder && twin.SourceId == source.Id && twin.RelativePath is not null
                && !File.Exists(Path.Combine(source.Origin, twin.RelativePath));
            if (moved)
            {
                ProjectStore.UpdateItem(folder, twin with { Name = item.Name, RelativePath = item.RelativePath });
                ProjectStore.DeleteItem(folder, item.Id);
                // D235: at its new place it is in the folder again.
                if (twin.Gone) ProjectStore.SetGone(folder, [], [twin.Id], _time.GetUtcNow());
            }
            else
            {
                if (source.Kind == SourceKind.Folder)
                    ProjectStore.UpdateItem(folder, item with
                    {
                        State = SourceItemState.Duplicate, ErrorCode = ErrorCodes.SourceDuplicate, OriginalSha256 = sha ?? item.OriginalSha256,
                        OriginalSize = size ?? item.OriginalSize, ErrorArgs = new Dictionary<string, string> { ["twin"] = twin.Id.ToString("D") },
                    });
                else ProjectStore.DeleteSource(folder, source.Id);
                told = new Dictionary<string, string>
                {
                    ["project"] = job.ProjectId.ToString("D"), ["name"] = Path.GetFileName(input) is { Length: > 0 } n && source.Kind != SourceKind.Link ? n : item.Name,
                    ["source"] = twinSource?.Name ?? "", ["item"] = twin.Name,
                };
            }
            if (source.Kind == SourceKind.File) DropUpload(folder, source.Origin);
            SafeLog(DiagnosticLevels.Info, EventCodes.SourceDuplicateSkipped, new Dictionary<string, string> { ["name"] = item.Name, ["source"] = twinSource?.Name ?? "", ["moved"] = moved ? "true" : "false" });
        }
        if (told is not null) Raise(HostEventKinds.SourcesDuplicate, told);
        RaiseSources(job.ProjectId);
        return null;
    }

    /// <summary>A link added before its title was known takes it once it is read.</summary>
    void RenameLinkSource(Job job, string title)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(job.ProjectId);
            var data = ProjectStore.ReadSources(folder);
            if (data.Sources.FirstOrDefault(s => s.Id == job.SourceId) is not { } source || source.Name != source.Origin) return;
            ProjectStore.RenameSource(folder, source.Id, title);
            if (data.Items.FirstOrDefault(i => i.Id == job.ItemId) is { } item && item.Name == source.Origin)
                ProjectStore.UpdateItem(folder, item with { Name = title });
        }
        RaiseSources(job.ProjectId);
    }

    /// <summary>S9: how many originals were hashed in this process (the tests check a retry does not hash again).</summary>
    internal static int OriginalHashes;

    static async Task<(long Size, string Sha)> HashFileAsync(string path, CancellationToken stop)
    {
        Interlocked.Increment(ref OriginalHashes);
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, FileOptions.SequentialScan | FileOptions.Asynchronous);
        var hash = await SHA256.HashDataAsync(stream, stop).ConfigureAwait(false);
        return (stream.Length, Convert.ToHexStringLower(hash));
    }

    void Progress(Job job, double fraction)
    {
        var percent = (int)Math.Round(fraction * 100);
        lock (_acquisitionSync)
        {
            if (_progress.TryGetValue(job.ItemId, out var old) && old == percent) return;
            _progress[job.ItemId] = percent;
        }
        var now = Environment.TickCount64;
        if (now - Interlocked.Read(ref _lastSourcesProgress) < 250 && percent < 100) return;
        Interlocked.Exchange(ref _lastSourcesProgress, now);
        Raise(HostEventKinds.SourcesProgress, new Dictionary<string, string>
        {
            ["project"] = job.ProjectId.ToString("D"), ["source"] = job.SourceId.ToString("D"), ["item"] = job.ItemId.ToString("D"),
            ["percent"] = percent.ToString(CultureInfo.InvariantCulture),
        });
    }

    /// <summary>Stops the running file when it is the project's and belongs to the source (or item) given, or any running
    /// file when the three are null.</summary>
    void CancelJobOf(Guid? projectId, Guid? sourceId, Guid? itemId)
    {
        CancellationTokenSource? stop = null;
        lock (_acquisitionSync)
        {
            if (_currentJob is not null && (projectId is null || _currentProject == projectId && (_currentSource == sourceId || _currentItem == itemId)))
                stop = _currentJob;
        }
        try { stop?.Cancel(); }
        catch (ObjectDisposedException) { }
    }

    void RaiseSources(Guid projectId) =>
        Raise(HostEventKinds.SourcesChanged, ClipperException.Arg("project", projectId.ToString("D")));

    /// <summary>The audio models are ready for language detection: the engine installed and checked
    /// and the transcription model in place.</summary>
    bool AudioEngineReady() =>
        RequiredPackages().Where(p => p.Group != ModelGroups.Tools).All(PackageReady) && EngineChecked();

    async Task StopSourcesAsync()
    {
        lock (_acquisitionSync) _openProject = null;
        CancelJobOf(null, null, null);
        // The preparation is cancelled before the shared inference process is stopped, so a running
        // transcription never holds the shutdown (review 1).
        CancelPreparationOf(null);
        CancelExtraction();
        _watch.Dispose();
        await _language.StopAsync().ConfigureAwait(false);
        await StopPreparationAsync().ConfigureAwait(false);
    }
}
