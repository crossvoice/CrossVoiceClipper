using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Export;
using CrossVoiceClipper.Engine.Infrastructure.FileSystem;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

public sealed class ExportOptions
{
    /// <summary>Where a .cvo's Opus files are encoded before they are packed; data/work/export by default.</summary>
    public string? WorkFolder { get; init; }
    /// <summary>The export folder used while none is set (D117); Documents\CrossVoice Clipper\… by default.</summary>
    public string? DefaultFolder { get; init; }
    internal IExportEncoder? Encoder { get; init; }
}

/// <summary>Slice S8, exports (D17, D26, D29, D30, D45–D48, D116–D121): global export profiles, the export folder, and a
/// project's export to an audio folder with its catalog or to a CrossVoice Overlay Profile. One export runs at a time,
/// in the background; exporting again to a folder synchronizes it with the Library (D118).</summary>
public sealed partial class ClipperEngine
{
    const string ExportProfileKey = "export_profile";
    const string ExportVoiceKey = "export_voice";
    const string AllCharacters = "all";
    /// <summary>D167: Overlay's Gameplay limit per variant, 10 minutes since its C6-APO01 (it was 10 s when S8 was built, D121 point 4).</summary>
    const long OverlayMaxClipMs = 10 * 60 * 1000;

    static readonly DateTimeOffset BuiltInCreated = new(2026, 11, 20, 0, 0, 0, TimeSpan.Zero);

    /// <summary>The four built-in profiles (D29) with the encoding of D45.</summary>
    static readonly IReadOnlyList<ExportProfileRow> BuiltInProfiles =
    [
        new("overlay", "CrossVoice Overlay", true, ExportTarget.Cvo, ExportFormats.Opus, ExportFormats.OverlayOpusKbps, 48000, 0, BuiltInCreated, null),
        new("wav-48", "WAV 48 kHz", true, ExportTarget.AudioFolder, ExportFormats.Wav, null, 48000, 1, BuiltInCreated, null),
        new("flac", "FLAC", true, ExportTarget.AudioFolder, ExportFormats.Flac, null, 48000, 2, BuiltInCreated, null),
        new("opus-ogg", "Opus / OGG", true, ExportTarget.AudioFolder, ExportFormats.Opus, ExportFormats.OverlayOpusKbps, 48000, 3, BuiltInCreated, null),
    ];

    IExportEncoder _encoder = null!;
    string _exportWork = null!;
    string? _defaultExportFolder;

    /// <summary>Guards the export state below; taken inside the Engine's lock, never around it.</summary>
    readonly object _exportSync = new();
    ExportRunDto? _exportRunning;
    CancellationTokenSource? _exportCancel;
    Task? _exportTask;
    readonly Dictionary<Guid, ExportRunDto> _exportLast = [];
    long _lastExportProgress;

    void InitializeExports(EngineOptions options)
    {
        _encoder = options.Exports.Encoder ?? new FfmpegExportEncoder(() => _store.FfmpegExe);
        _exportWork = options.Exports.WorkFolder ?? Path.Combine(options.DataDirectory, "work", "export");
        _defaultExportFolder = options.Exports.DefaultFolder;
        try { if (Directory.Exists(_exportWork)) Directory.Delete(_exportWork, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        var existing = _app.ListExportProfiles().ToDictionary(p => p.Id);
        foreach (var builtIn in BuiltInProfiles)
            if (!existing.TryGetValue(builtIn.Id, out var stored) || stored with { LastUsedUtc = null, CreatedUtc = BuiltInCreated } != builtIn)
                _app.SaveExportProfile(builtIn with { LastUsedUtc = stored?.LastUsedUtc });
    }

    // ------------------------------------------------------------------ profiles

    public IReadOnlyList<ExportProfileDto> ListExportProfiles()
    {
        lock (_sync) return _app.ListExportProfiles().Select(ToDto).ToList();
    }

    static ExportProfileDto ToDto(ExportProfileRow p) =>
        new(p.Id, p.Name, p.BuiltIn, p.Target, p.Format, p.BitrateKbps, p.SampleRate, p.LastUsedUtc, ExportNames.FolderName(p.Name));

    public ExportProfileDto CreateExportProfile(ExportProfileRequest request)
    {
        lock (_sync)
        {
            var profiles = _app.ListExportProfiles();
            var row = ValidProfile(request, profiles, null) with
            {
                Id = Guid.NewGuid().ToString("N"),
                Position = profiles.Count == 0 ? 0 : profiles.Max(p => p.Position) + 1,
                CreatedUtc = _time.GetUtcNow(),
            };
            _app.SaveExportProfile(row);
            Log(DiagnosticLevels.Info, EventCodes.ExportProfileCreated, ClipperException.Arg("name", row.Name));
            Raise(HostEventKinds.ExportsChanged);
            return ToDto(row);
        }
    }

    public ExportProfileDto UpdateExportProfile(string id, ExportProfileRequest request)
    {
        lock (_sync)
        {
            var profiles = _app.ListExportProfiles();
            var current = profiles.FirstOrDefault(p => p.Id == id) ?? throw new ClipperException(ErrorCodes.ExportProfileNotFound, id);
            if (current.BuiltIn) throw new ClipperException(ErrorCodes.ExportProfileReadOnly, id, ClipperException.Arg("name", current.Name));
            var row = ValidProfile(request, profiles, id) with
            {
                Id = id, Position = current.Position, CreatedUtc = current.CreatedUtc, LastUsedUtc = current.LastUsedUtc,
            };
            _app.SaveExportProfile(row);
            Log(DiagnosticLevels.Info, EventCodes.ExportProfileChanged, ClipperException.Arg("name", row.Name));
            Raise(HostEventKinds.ExportsChanged);
            return ToDto(row);
        }
    }

    /// <summary>Deletes a profile of the user's own; the folders it exported stay (D121 point 15).</summary>
    public void DeleteExportProfile(string id)
    {
        lock (_sync)
        {
            var current = _app.ListExportProfiles().FirstOrDefault(p => p.Id == id) ?? throw new ClipperException(ErrorCodes.ExportProfileNotFound, id);
            if (current.BuiltIn) throw new ClipperException(ErrorCodes.ExportProfileReadOnly, id, ClipperException.Arg("name", current.Name));
            _app.DeleteExportProfile(id);
            Log(DiagnosticLevels.Info, EventCodes.ExportProfileDeleted, ClipperException.Arg("name", current.Name));
            Raise(HostEventKinds.ExportsChanged);
        }
    }

    /// <summary>A profile's fields (D121 point 15): a name of 1–40 characters whose folder no other profile uses, a format
    /// among the six, a bitrate for lossy formats only, 48 or 44.1 kHz; Opus is always 48 kHz, and a .cvo always Overlay's
    /// Opus.</summary>
    static ExportProfileRow ValidProfile(ExportProfileRequest request, IReadOnlyList<ExportProfileRow> profiles, string? except)
    {
        var name = (request.Name ?? "").Trim();
        if (name.Length == 0 || name.Any(char.IsControl)) throw new ClipperException(ErrorCodes.ExportProfileNameEmpty);
        if (name.Length > 40) throw new ClipperException(ErrorCodes.ExportProfileNameTooLong, args: ClipperException.Arg("max", "40"));
        var folder = ExportNames.FolderName(name);
        if (ProjectName.IsReservedDeviceName(folder)) throw new ClipperException(ErrorCodes.ExportProfileNameInvalid, name, ClipperException.Arg("name", name));
        if (profiles.Any(p => p.Id != except && (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)
                                                  || string.Equals(ExportNames.FolderName(p.Name), folder, StringComparison.OrdinalIgnoreCase))))
            throw new ClipperException(ErrorCodes.ExportProfileNameTaken, name, ClipperException.Arg("name", name));
        if (!Enum.IsDefined(request.Target)) throw new ClipperException(ErrorCodes.ExportProfileInvalid, "target", ClipperException.Arg("field", "target"));
        if (request.Target == ExportTarget.Cvo)
            return new ExportProfileRow("", name, false, ExportTarget.Cvo, ExportFormats.Opus, ExportFormats.OverlayOpusKbps, 48000, 0, default, null);
        if (!ExportFormats.All.Contains(request.Format)) throw new ClipperException(ErrorCodes.ExportProfileInvalid, request.Format, ClipperException.Arg("field", "format"));
        int? bitrate = null;
        if (!ExportFormats.IsLossless(request.Format))
        {
            if (request.BitrateKbps is not { } kbps || kbps < ExportFormats.MinKbps || kbps > ExportFormats.MaxKbps)
                throw new ClipperException(ErrorCodes.ExportProfileInvalid, $"{request.BitrateKbps}", ClipperException.Arg("field", "bitrate"));
            bitrate = kbps;
        }
        var rate = request.Format == ExportFormats.Opus ? 48000 : request.SampleRate;
        if (!ExportFormats.SampleRates.Contains(rate)) throw new ClipperException(ErrorCodes.ExportProfileInvalid, $"{rate}", ClipperException.Arg("field", "sampleRate"));
        return new ExportProfileRow("", name, false, ExportTarget.AudioFolder, request.Format, bitrate, rate, 0, default, null);
    }

    // ------------------------------------------------------------------ the export folder (D117)

    public ExportFolderDto GetExportFolder()
    {
        lock (_sync) return ExportFolder();
    }

    ExportFolderDto ExportFolder()
    {
        var set = _app.Get(AppStore.KeyExportFolder);
        return set is not null ? new ExportFolderDto(set, false) : new ExportFolderDto(DefaultExportFolder(), true);
    }

    /// <summary>Documents\CrossVoice Clipper\Exportaciones (or «Exports» in English), named in the interface language.</summary>
    string DefaultExportFolder()
    {
        if (_defaultExportFolder is not null) return _defaultExportFolder;
        // L1: on Linux .NET's MyDocuments is the home folder itself; XDG's documents folder is the user's «Documentos».
        var documents = OperatingSystem.IsWindows()
            ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            : Infrastructure.Platform.LinuxSystem.DocumentsFolder();
        var name = (_app.Get(AppStore.KeyLanguage) ?? Languages.English) == Languages.Spanish ? "Exportaciones" : "Exports";
        return Path.Combine(documents, "CrossVoice Clipper", name);
    }

    /// <summary>Sets the export folder; it is created when it does not exist. What was exported stays where it is.</summary>
    public ExportFolderDto SetExportFolder(string path)
    {
        lock (_sync)
        {
            string folder;
            try { folder = Folders.Normalize(path); }
            catch (ClipperException ex) { throw new ClipperException(ErrorCodes.ExportFolderUnavailable, ex.Detail, ClipperException.Arg("path", path ?? ""), ex); }
            // Exports never go inside the library, where they would mix with the projects (D117, review 13).
            if (ConfiguredRoot() is { } library && (Folders.SamePath(library, folder) || Inside(folder, library)))
                throw new ClipperException(ErrorCodes.ExportFolderInLibrary, folder, ClipperException.Arg("path", folder));
            if (!Folders.CanWrite(folder, create: true))
                throw new ClipperException(ErrorCodes.ExportFolderUnavailable, folder, ClipperException.Arg("path", folder));
            _app.Set((AppStore.KeyExportFolder, folder));
            Log(DiagnosticLevels.Info, EventCodes.ExportFolderChanged, ClipperException.Arg("path", folder));
            Raise(HostEventKinds.ExportsChanged);
            return ExportFolder();
        }
    }

    // ------------------------------------------------------------------ state and preview

    /// <summary>The Exportación tab (81 B): profiles, folder, the project's last choice, its running or last export and
    /// its history.</summary>
    public ExportStateDto GetExportState(Guid projectId)
    {
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), projectId));
            var voice = ProjectStore.ReadSetting(project.Folder, ExportVoiceKey);
            ExportRunDto? run;
            lock (_exportSync)
                run = _exportRunning is { } running && running.ProjectId == projectId ? running : _exportLast.GetValueOrDefault(projectId);
            var history = ProjectStore.ReadExportHistory(project.Folder)
                .Select(h => new ExportHistoryDto(h.Id, h.ProfileName, h.Target, h.VoiceName, h.Path, h.Files, h.Voicelines, h.Utc)).ToList();
            return new ExportStateDto(projectId, _app.ListExportProfiles().Select(ToDto).ToList(), ExportFolder(),
                ProjectStore.ReadSetting(project.Folder, ExportProfileKey), Guid.TryParse(voice, out var id) ? id : null, voice == AllCharacters,
                run, history);
        }
    }

    public ExportPreviewDto PreviewExport(Guid projectId, ExportRequest request)
    {
        ReadyTones(projectId);
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), projectId));
            var plan = Plan(project, request);
            return ToPreview(projectId, request, plan);
        }
    }

    ExportPreviewDto ToPreview(Guid projectId, ExportRequest request, ExportPlan plan)
    {
        string? blocked = plan.Blocked;
        lock (_exportSync) if (blocked is null && _exportRunning is not null) blocked = "exporting";
        var voicelines = plan.Voicelines.Select(v => new ExportVoicelineDto(v.Category.Id, v.Category.Name, v.Files.Count)).ToList();
        return new ExportPreviewDto(projectId, request.ProfileId, plan.Profile?.Target ?? ExportTarget.AudioFolder, plan.Voice?.Id, plan.Destination,
            plan.CvoFile, plan.Files.Count, voicelines, plan.Pending, plan.OtherCategories, plan.LongClips, plan.Sync, plan.Characters, blocked, plan.PreviousUtc,
            plan.CvoFile is not null && plan.Voice is { } voice ? CvoWriter.ProfileName(voice.Name, plan.ProjectName) : null);
    }

    // ------------------------------------------------------------------ the plan

    enum PlannedAction { Add, Change, Same }

    sealed record PlannedFile(ClipRecord Clip, string Master, VoiceRecord Voice, CategoryDto Category, int Number, string File,
        ExportFileRecord? Previous, PlannedAction Action, CatalogEntry Entry, string Encoding, Evening? Evening);

    sealed record ExportPlan(
        ExportProfileRow? Profile,
        EncodeSpec Spec,
        string ProjectName,
        string Destination,
        string FolderKey,
        string? CvoFile,
        VoiceRecord? Voice,
        IReadOnlyList<PlannedFile> Files,
        IReadOnlyList<(CategoryDto Category, List<PlannedFile> Files)> Voicelines,
        // Records of clips no longer exported whose file can go, and the ones changed outside Clipper that stay.
        IReadOnlyList<ExportFileRecord> Removed,
        IReadOnlyList<ExportFileRecord> Untouched,
        // Records of other characters that still exist and are outside this export, kept as they are.
        IReadOnlyList<ExportFileRecord> Others,
        IReadOnlyDictionary<string, int> Numbers,
        IReadOnlySet<string> RecordedNames,
        int Pending,
        int OtherCategories,
        int LongClips,
        ExportSyncDto? Sync,
        IReadOnlyList<ExportCharacterDto> Characters,
        string? Blocked,
        DateTimeOffset? PreviousUtc);

    /// <summary>The name of each character and category in file names (D119, D121 point 8): its words joined, or its
    /// position when nothing of it is left (<c>Character2</c>, <c>Category5</c>); two that come out the same get their
    /// position too, so no two characters or categories share a name in a folder.</summary>
    static Dictionary<T, string> Tokens<T>(IReadOnlyList<(T Key, string Name)> items, string fallback) where T : notnull
    {
        var raw = items.Select((x, i) => (x.Key, Token: ExportNames.JoinWords(x.Name, fallback + (i + 1).ToString(CultureInfo.InvariantCulture)), Position: i + 1)).ToList();
        var shared = raw.GroupBy(x => x.Token, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).SelectMany(g => g).Select(x => x.Key).ToHashSet();
        return raw.ToDictionary(x => x.Key, x => shared.Contains(x.Key) ? x.Token + x.Position.ToString(CultureInfo.InvariantCulture) : x.Token);
    }

    /// <summary>What an export would write, against what the previous export to the same folder wrote (D118). Only
    /// published clips with a character and an active category go (D24, D108). Numbers are per character and category and
    /// never change in a folder: a clip keeps its own, a clip edited in the Library inherits the one of the clip it came
    /// from, and a new clip takes the next after the highest ever used.</summary>
    ExportPlan Plan(ScannedProject project, ExportRequest request)
    {
        var folder = project.Folder;
        var profile = _app.ListExportProfiles().FirstOrDefault(p => p.Id == request.ProfileId);
        var spec = (profile is null ? EncodeSpec.OverlayOpus
            : profile.Target == ExportTarget.Cvo ? EncodeSpec.OverlayOpus : new EncodeSpec(profile.Format, profile.BitrateKbps, profile.SampleRate))
            with { Level = LevelFor(folder) };
        var projectName = project.Record!.Name;
        var exportRoot = ExportFolder().Folder;
        var destination = Path.Combine(exportRoot, project.FolderName, ExportNames.FolderName(profile?.Name ?? "Export"));
        var folderKey = FolderKey(destination);

        var voices = ProjectStore.ReadVoiceList(folder).OrderBy(v => v.Position).ToList();
        var link = project.Record.Template;
        var template = link is null ? null : _app.GetTemplate(link.TemplateId);
        HashSet<string> enabled = template is null || link is null ? [] : ProjectSwitches.Enabled(template.Categories, link.Switches);
        var categories = template?.Categories.Where(c => enabled.Contains(c.Id)).ToList() ?? [];
        var categoryById = categories.ToDictionary(c => c.Id);
        var voiceTokens = Tokens(voices.Select(v => (v.Id, v.Name)).ToList(), "Character");
        var categoryTokens = Tokens((template?.Categories ?? []).Select(c => (c.Id, c.Name)).ToList(), "Category");
        // N2: composed clips go out like real ones (D118's numbers), marked in the name and the catalog (D212).
        var composed = ProjectStore.ReadComposed(folder).ToDictionary(c => c.Id);
        var clips = ProjectStore.ReadClips(folder).Concat(composed.Values.Select(c => new ClipRecord(c.Id, Guid.Empty, ClipKind.Speech, 0, c.DurationMs, c.Text,
            c.Translation, c.TranslationLanguage, c.VoiceId, false, c.CategoryId, null, c.State, [], c.Model, c.Cleaned, c.MasterFile, c.Sha256, [], c.CreatedUtc,
            c.Reviewed))).ToList();
        var data = ProjectStore.ReadSources(folder);
        var items = data.Items.ToDictionary(i => i.Id);
        var sources = data.Sources.ToDictionary(s => s.Id);

        var characters = voices.Select(v => new ExportCharacterDto(v.Id, v.Name,
            clips.Count(c => c.VoiceId == v.Id && c.State == ClipState.Published && c.CategoryId is { } k && categoryById.ContainsKey(k)),
            clips.Count(c => c.VoiceId == v.Id && c.State == ClipState.Pending))).ToList();

        string? blocked = null;
        VoiceRecord? voice = null;
        if (profile is null) blocked = "unknownProfile";
        if (request.VoiceId is { } wanted) voice = voices.FirstOrDefault(v => v.Id == wanted) ?? throw new ClipperException(ErrorCodes.VoiceNotFound, wanted.ToString("D"));
        if (blocked is null && profile!.Target == ExportTarget.Cvo && voice is null) blocked = "noCharacter";
        HashSet<Guid> chosen = voice is null ? voices.Select(v => v.Id).ToHashSet() : [voice.Id];
        var cvoFile = profile?.Target == ExportTarget.Cvo && voice is not null ? voice.Name + ".cvo" : null;

        var wantedClips = clips.Where(c => c.VoiceId is { } v && chosen.Contains(v)).ToList();
        var pending = wantedClips.Count(c => c.State == ClipState.Pending);
        var published = wantedClips.Where(c => c.State == ClipState.Published).ToList();
        var otherCategories = published.Count(c => c.CategoryId is not { } k || !categoryById.ContainsKey(k));
        // Source order: the source's position, the file's position in it, then the clip's start.
        (int Source, int Item) Order(ClipRecord c) => items.TryGetValue(c.ItemId, out var item)
            ? (sources.GetValueOrDefault(item.SourceId)?.Position ?? 0, item.Position)
            : (int.MaxValue, int.MaxValue);
        var exported = published.Where(c => c.CategoryId is { } k && categoryById.ContainsKey(k))
            .OrderBy(Order).ThenBy(c => c.StartMs).ThenBy(c => c.CreatedUtc).ThenBy(c => c.Id, StringComparer.Ordinal).ToList();
        var exportedIds = exported.Select(c => c.Id).ToHashSet();

        var (recorded, lastNumbers) = ProjectStore.ReadExportState(folder, folderKey);
        var byClip = recorded.ToDictionary(r => r.ClipId);
        var numbers = new Dictionary<string, int>(lastNumbers);
        foreach (var r in recorded) numbers[r.Series] = Math.Max(numbers.GetValueOrDefault(r.Series), r.Number);
        var claimed = new HashSet<string>();
        var assigned = new Dictionary<string, ExportFileRecord?>();
        string Series(ClipRecord c) => ExportFileRecord.ExportSeries(c.VoiceId!.Value, c.CategoryId!);
        // A clip keeps its own number, then an edited clip takes the number of the clip it came from (S7's history).
        foreach (var clip in exported)
            if (byClip.TryGetValue(clip.Id, out var own) && own.Series == Series(clip) && claimed.Add(own.ClipId)) assigned[clip.Id] = own;
        var parent = new Dictionary<string, string>();
        foreach (var edit in ProjectStore.ReadEdits(folder))
            if (edit.Before.Count > 0 && edit.After.Count > 0 && edit.After[0] != edit.Before[0].Id) parent[edit.After[0]] = edit.Before[0].Id;
        foreach (var clip in exported.Where(c => !assigned.ContainsKey(c.Id)))
        {
            var at = clip.Id;
            for (var step = 0; step < 1000 && parent.TryGetValue(at, out var before); step++)
            {
                at = before;
                if (byClip.TryGetValue(at, out var ancestor) && ancestor.Series == Series(clip) && !exportedIds.Contains(at) && claimed.Add(at))
                {
                    assigned[clip.Id] = ancestor;
                    break;
                }
            }
        }

        var language = _app.Get(AppStore.KeyLanguage) ?? Languages.English;
        var extension = profile?.Target == ExportTarget.Cvo ? "" : ExportFormats.Extension(spec.Format);
        var planned = new List<PlannedFile>();
        // D316: each character's tone, when Ajustes evens it out. It joins the key of its clips' files, so switching it writes them again.
        var tones = EvenToneOn() ? voices.ToDictionary(v => v.Id, v => StoredTone(folder, v.Id)) : [];
        foreach (var clip in exported)
        {
            var who = voices.First(v => v.Id == clip.VoiceId);
            var category = categoryById[clip.CategoryId!];
            var previous = assigned.GetValueOrDefault(clip.Id);
            var series = Series(clip);
            var number = previous?.Number ?? (numbers[series] = numbers.GetValueOrDefault(series) + 1);
            var isComposed = composed.TryGetValue(clip.Id, out var composedClip);
            var file = ExportNames.FromTokens(voiceTokens[who.Id], categoryTokens[category.Id], number, clip.Kind == ClipKind.Speech ? clip.Text : null)
                + (isComposed ? ExportNames.ComposedSuffix : "") + extension;
            var master = Path.Combine(folder, clip.MasterFile.Replace('/', Path.DirectorySeparatorChar));
            var evening = clip.Kind == ClipKind.Speech && tones.GetValueOrDefault(who.Id) is { } tone
                ? new Evening(tone, composedClip?.Pieces.Select(p => (p.StartMs, p.EndMs)).ToList()) : null;
            var encoding = spec.Key + (evening is null ? "" : ":" + evening.Tone.Key);
            var action = PlannedAction.Add;
            if (previous is not null)
            {
                var same = previous.File == file && previous.SourceSha256 == clip.Sha256 && previous.Encoding == encoding;
                if (same && profile?.Target != ExportTarget.Cvo) same = CachedSha(Path.Combine(destination, file)) == previous.FileSha256;
                action = same ? PlannedAction.Same : PlannedAction.Change;
            }
            items.TryGetValue(clip.ItemId, out var item);
            var source = item is null ? null : sources.GetValueOrDefault(item.SourceId);
            var origin = source?.Kind == SourceKind.Link ? source.Origin : item?.RelativePath ?? item?.Name ?? "";
            var translation = clip.TranslationLanguage == language ? clip.Translation : null;
            var entry = new CatalogEntry(clip.Id, file, who.Name, category.Name, number, clip.Kind == ClipKind.Speech ? "speech" : "sound",
                clip.Kind == ClipKind.Speech ? clip.Text : "", translation, translation is null ? null : language, origin,
                clip.StartMs / 1000.0, clip.EndMs / 1000.0, clip.DurationMs / 1000.0, clip.Reviewed ? "person" : "system", clip.Model, clip.CreatedUtc,
                action == PlannedAction.Same ? previous!.FileSha256 : "", isComposed,
                isComposed ? composedClip!.Pieces.Select(p => new CatalogPiece(p.Origin, p.StartMs / 1000.0, p.EndMs / 1000.0, p.Text)).ToList() : null);
            planned.Add(new PlannedFile(clip, master, who, category, number, file, previous, action, entry, encoding, evening));
        }

        // Kept as they are: records of a character that still exists, outside this export, whose clip this export does not
        // write (a clip given to another character leaves its old file). Everything else not claimed leaves (review 1).
        var existing = voices.Select(v => v.Id).ToHashSet();
        var others = recorded.Where(r => existing.Contains(r.VoiceId) && !chosen.Contains(r.VoiceId) && !exportedIds.Contains(r.ClipId) && !claimed.Contains(r.ClipId)).ToList();
        var leaving = recorded.Where(r => !claimed.Contains(r.ClipId) && !others.Contains(r)).ToList();
        var removed = new List<ExportFileRecord>();
        var untouched = new List<ExportFileRecord>();
        foreach (var r in leaving)
        {
            if (profile?.Target == ExportTarget.Cvo) { removed.Add(r); continue; }
            var path = Path.Combine(destination, r.File);
            if (!File.Exists(path)) continue;
            if (CachedSha(path) == r.FileSha256) removed.Add(r);
            else untouched.Add(r);
        }

        // Two files with one name would overwrite each other: a renamed character or category can make an old file of a
        // kept character take a name this export needs (review 4).
        var names = new HashSet<string>(others.Select(o => o.File), StringComparer.OrdinalIgnoreCase);
        if (blocked is null && profile?.Target == ExportTarget.AudioFolder && planned.Any(p => !names.Add(p.File))) blocked = "names";

        List<(CategoryDto Category, List<PlannedFile> Files)> voicelines = profile?.Target == ExportTarget.Cvo
            ? categories.Select(c => (c, planned.Where(p => p.Category.Id == c.Id).ToList())).ToList()
            : [];
        if (blocked is null && planned.Count == 0) blocked = "noClips";
        var longClips = profile?.Target == ExportTarget.Cvo ? planned.Count(p => p.Clip.DurationMs > OverlayMaxClipMs) : 0;
        DateTimeOffset? previousUtc = null;
        if (cvoFile is not null && File.Exists(Path.Combine(destination, cvoFile))) previousUtc = File.GetLastWriteTimeUtc(Path.Combine(destination, cvoFile));
        else if (profile?.Target == ExportTarget.AudioFolder && recorded.Count > 0)
            previousUtc = ProjectStore.ReadExportHistory(folder).FirstOrDefault(h => h.FolderKey == folderKey)?.Utc;
        var sync = profile?.Target == ExportTarget.AudioFolder && recorded.Count > 0
            ? new ExportSyncDto(planned.Count(p => p.Action == PlannedAction.Add), planned.Count(p => p.Action == PlannedAction.Change),
                removed.Count, planned.Count(p => p.Action == PlannedAction.Same), untouched.Count)
            : null;
        var recordedNames = recorded.Select(r => r.File).ToHashSet(StringComparer.OrdinalIgnoreCase);
        // Files a stopped export had already put in place (its journal) are Clipper's too (review 2).
        foreach (var name in ReadJournal(folder, folderKey)) recordedNames.Add(name);
        return new ExportPlan(profile, spec, projectName, destination, folderKey, cvoFile, voice, planned, voicelines, removed, untouched, others,
            numbers, recordedNames, pending, otherCategories, longClips, sync, characters, blocked, previousUtc);
    }

    /// <summary>Whether <paramref name="path"/> is inside <paramref name="folder"/> (not the folder itself, not a parent of it).</summary>
    static bool Inside(string path, string folder)
    {
        var parent = Path.GetFullPath(folder);
        if (!Path.EndsInDirectorySeparator(parent)) parent += Path.DirectorySeparatorChar;
        return Path.GetFullPath(path).StartsWith(parent, StringComparison.OrdinalIgnoreCase);
    }

    static string FolderKey(string destination) => Path.GetFullPath(destination).TrimEnd('\\').ToUpperInvariant();

    static string? FileSha(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            return Convert.ToHexStringLower(SHA256.HashData(stream));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>Hashes of exported files by path, size and time, so a preview does not read every file again while the
    /// Library changes (review 5).</summary>
    readonly Dictionary<string, (long Length, DateTime Written, string Sha)> _exportHashes = new(StringComparer.OrdinalIgnoreCase);

    string? CachedSha(string path)
    {
        FileInfo info;
        try
        {
            info = new FileInfo(path);
            if (!info.Exists) return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { return null; }
        lock (_exportHashes)
            if (_exportHashes.TryGetValue(path, out var known) && known.Length == info.Length && known.Written == info.LastWriteTimeUtc) return known.Sha;
        var sha = FileSha(path);
        if (sha is null) return null;
        lock (_exportHashes)
        {
            if (_exportHashes.Count > 20_000) _exportHashes.Clear();
            _exportHashes[path] = (info.Length, info.LastWriteTimeUtc, sha);
        }
        return sha;
    }

    // ------------------------------------------------------------------ the journal of a folder being changed

    const string JournalKey = "export_journal:";

    /// <summary>The files an export is putting in place in a folder, written before the first move and cleared with the
    /// export's record: if the Host stops or a move fails, the next export knows they are Clipper's (review 2).</summary>
    static IReadOnlyList<string> ReadJournal(string projectFolder, string folderKey)
    {
        var text = ProjectStore.ReadSetting(projectFolder, JournalKey + folderKey);
        if (string.IsNullOrEmpty(text)) return [];
        try { return JsonSerializer.Deserialize<List<string>>(text) ?? []; }
        catch (JsonException) { return []; }
    }

    // ------------------------------------------------------------------ running an export

    /// <summary>Starts an export in the background and returns it running; its progress and end arrive as events.</summary>
    public ExportRunDto StartExport(Guid projectId, ExportRequest request)
    {
        ReadyTones(projectId);
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), projectId));
            var plan = Plan(project, request);
            lock (_exportSync)
            {
                var blocked = plan.Blocked ?? (_exportRunning is not null ? "exporting" : null);
                if (blocked is not null) throw new ClipperException(ErrorCodes.ExportBlocked, blocked, ClipperException.Arg("reason", blocked));
            }
            var profile = plan.Profile!;
            if (_app.Get(AppStore.KeyExportFolder) is null) _app.Set((AppStore.KeyExportFolder, ExportFolder().Folder));
            ProjectStore.WriteSetting(project.Folder, ExportProfileKey, profile.Id);
            ProjectStore.WriteSetting(project.Folder, ExportVoiceKey, plan.Voice?.Id.ToString("D") ?? AllCharacters);
            var total = plan.Files.Count(f => profile.Target == ExportTarget.Cvo || f.Action != PlannedAction.Same);
            var path = plan.CvoFile is null ? plan.Destination : Path.Combine(plan.Destination, plan.CvoFile);
            var run = new ExportRunDto(projectId, profile.Id, profile.Name, profile.Target, ExportOutcome.Running, 0, total, path, plan.Sync,
                plan.Voicelines.Count, plan.Files.Count, 0, null, null, _time.GetUtcNow());
            var cancel = new CancellationTokenSource();
            lock (_exportSync)
            {
                _exportRunning = run;
                _exportCancel = cancel;
                _exportTask = Task.Run(() => RunExportAsync(project.Folder, plan, run, cancel.Token));
            }
            Raise(HostEventKinds.ExportsChanged, new Dictionary<string, string> { ["project"] = projectId.ToString("D") });
            return run;
        }
    }

    /// <summary>Cancels the project's running export; returns this project's export as it is now.</summary>
    public ExportRunDto? CancelExport(Guid projectId)
    {
        lock (_exportSync)
        {
            if (_exportRunning is { } run && run.ProjectId == projectId)
            {
                _exportCancel?.Cancel();
                return run;
            }
            return _exportLast.GetValueOrDefault(projectId);
        }
    }

    async Task RunExportAsync(string projectFolder, ExportPlan plan, ExportRunDto run, CancellationToken cancellation)
    {
        ExportRunDto result = run with { Outcome = ExportOutcome.Failed, Error = ErrorCodes.ExportFailed };
        var temporary = new List<string>();
        try
        {
            var (records, bytes) = plan.Profile!.Target == ExportTarget.Cvo
                ? await RunCvoAsync(projectFolder, plan, run, temporary, cancellation).ConfigureAwait(false)
                : await RunFolderAsync(projectFolder, plan, run, temporary, cancellation).ConfigureAwait(false);
            lock (_sync)
            {
                var now = _time.GetUtcNow();
                ProjectStore.SaveExport(projectFolder, plan.FolderKey, records, plan.Numbers, new ExportHistoryRecord(0, plan.FolderKey, plan.Profile.Id,
                    plan.Profile.Name, plan.Profile.Target, plan.Voice?.Name, run.Path, plan.Files.Count, plan.Voicelines.Count, now));
                ProjectStore.WriteSetting(projectFolder, JournalKey + plan.FolderKey, null);
                _app.SetExportProfileUsed(plan.Profile.Id, now);
            }
            result = run with { Outcome = ExportOutcome.Done, Done = run.Total, Bytes = bytes };
            SafeLog(DiagnosticLevels.Info, EventCodes.ExportDone, new Dictionary<string, string>
            {
                ["profile"] = plan.Profile.Name, ["files"] = plan.Files.Count.ToString(CultureInfo.InvariantCulture), ["path"] = run.Path,
            });
        }
        catch (OperationCanceledException)
        {
            result = run with { Outcome = ExportOutcome.Cancelled };
            SafeLog(DiagnosticLevels.Info, EventCodes.ExportCancelled, ClipperException.Arg("profile", plan.Profile!.Name));
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Any failure ends the export as failed, typed (review 3): a process that did not start, the 7z library, a
            // file in use.
            var typed = ex as ClipperException ?? new ClipperException(IsDiskFull(ex) ? ErrorCodes.ExportDiskFull : ErrorCodes.ExportFailed, ex.ToString(),
                ClipperException.Arg("path", run.Path), ex);
            result = run with { Outcome = ExportOutcome.Failed, Error = typed.Code, ErrorArgs = typed.Args };
            SafeLog(DiagnosticLevels.Error, typed.Code, typed.Args, typed.Detail);
        }
        finally
        {
            foreach (var path in temporary) DeleteTemporary(path, _exportWork);
            lock (_exportSync)
            {
                _exportRunning = null;
                _exportCancel?.Dispose();
                _exportCancel = null;
                _exportLast[run.ProjectId] = result;
            }
            Raise(HostEventKinds.ExportsChanged, new Dictionary<string, string> { ["project"] = run.ProjectId.ToString("D") });
        }
    }

    /// <summary>Deletes a temporary file; a folder only inside Clipper's own work folder, never in the user's export
    /// folder, where a folder with a temporary file's name is not Clipper's.</summary>
    static void DeleteTemporary(string path, string? workFolder = null)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
            else if (workFolder is not null && Directory.Exists(path) && Inside(path, workFolder)) Directory.Delete(path, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Temporary files a stopped export left in a folder: Clipper's own names, «.name.clipper-tmp» (review 6).</summary>
    static void SweepTemporary(string folder)
    {
        try
        {
            foreach (var file in Directory.EnumerateFiles(folder, ".*.clipper-tmp")) DeleteTemporary(file);
            foreach (var file in Directory.EnumerateFiles(folder, "catalog.*.clipper-tmp")) DeleteTemporary(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>D251: each job with the gain its clip is written with, when the project evens out its clips. The masters are measured
    /// in parallel, outside the Engine's lock, and a cancel stops the measuring; a master that cannot be read fails as it would encoding.</summary>
    async Task<List<EncodeJob>> LevelledAsync(ExportPlan plan, List<EncodeJob> jobs, CancellationToken cancellation)
    {
        if (!plan.Spec.Level || jobs.Count == 0) return jobs;
        // D316: a clip that is evened out is levelled where its audio is written.
        var gains = new double[jobs.Count];
        var options = new ParallelOptions { CancellationToken = cancellation, MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) };
        try
        {
            await Task.Run(() => Parallel.For(0, jobs.Count, options, i => gains[i] = jobs[i].Evened is null ? _levels.GainOf(jobs[i].Input) : 0), cancellation).ConfigureAwait(false);
        }
        catch (AggregateException ex) when (ex.InnerExceptions.Count > 0)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerExceptions[0]).Throw();
        }
        return [.. jobs.Select((job, i) => job with { GainDb = gains[i] })];
    }

    void ExportProgress(ExportRunDto run, int done)
    {
        var now = Environment.TickCount64;
        lock (_exportSync)
        {
            if (_exportRunning is null) return;
            _exportRunning = _exportRunning with { Done = done };
            if (done < run.Total && now - _lastExportProgress < 150) return;
            _lastExportProgress = now;
        }
        Raise(HostEventKinds.ExportProgress, new Dictionary<string, string>
        {
            ["project"] = run.ProjectId.ToString("D"), ["done"] = done.ToString(CultureInfo.InvariantCulture),
            ["total"] = run.Total.ToString(CultureInfo.InvariantCulture),
        });
    }

    /// <summary>Every file the export will replace, recycle or rewrite must be free: a catalog open in Excel or a clip open in a
    /// player stops the export before anything changes (review 2).</summary>
    static void RequireFree(IEnumerable<string> paths)
    {
        foreach (var path in paths.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!File.Exists(path)) continue;
            try
            {
                using var _ = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new ClipperException(ErrorCodes.ExportFileInUse, $"{path}: {ex.Message}", ClipperException.Arg("name", Path.GetFileName(path)), ex);
            }
        }
    }

    /// <summary>An audio folder (D118): new and changed files are written under temporary names first; once every file to
    /// change is free, the journal is written, the files are put in place, the catalog is written, and the files of clips no
    /// longer published go to the Recycle Bin. A cancel or a failure before the first move leaves the folder as it was; a
    /// failure after it is «incomplete», and the journal lets the next export finish the folder.</summary>
    async Task<(IReadOnlyList<ExportFileRecord> Records, long Bytes)> RunFolderAsync(string projectFolder, ExportPlan plan, ExportRunDto run,
        List<string> temporary, CancellationToken cancellation)
    {
        var destination = plan.Destination;
        try { Directory.CreateDirectory(destination); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ClipperException(ErrorCodes.ExportFolderUnavailable, ex.Message, ClipperException.Arg("path", destination), ex);
        }
        SweepTemporary(destination);
        var writing = plan.Files.Where(f => f.Action != PlannedAction.Same).ToList();
        foreach (var file in writing)
            if (File.Exists(Path.Combine(destination, file.File)) && !plan.RecordedNames.Contains(file.File))
                throw new ClipperException(ErrorCodes.ExportNameTaken, file.File, ClipperException.Arg("name", file.File));
        var catalogs = new[] { Path.Combine(destination, CatalogWriter.JsonFile), Path.Combine(destination, CatalogWriter.CsvFile) };
        var touched = writing.Select(f => Path.Combine(destination, f.File))
            .Concat(writing.Where(f => f.Previous is not null).Select(f => Path.Combine(destination, f.Previous!.File)))
            .Concat(plan.Removed.Select(r => Path.Combine(destination, r.File))).Concat(catalogs).ToList();
        RequireFree(touched);
        var jobs = writing.Select(f => ToneJob(f, Path.Combine(destination, "." + f.File + ".clipper-tmp"), plan.Spec.Level)).ToList();
        temporary.AddRange(jobs.Select(j => j.Output));
        // A master's own copy, unless its clip is evened out (D316).
        var copied = plan.Spec.IsMasterCopy ? jobs.Where(j => j.Evened is null).ToList() : [];
        var encoded = plan.Spec.IsMasterCopy ? jobs.Where(j => j.Evened is not null).ToList() : jobs;
        if (encoded.Count > 0 && !_encoder.Ready) throw new ClipperException(ErrorCodes.ExportToolsMissing, "FFmpeg is not installed");
        for (var i = 0; i < copied.Count; i++)
        {
            cancellation.ThrowIfCancellationRequested();
            File.Copy(copied[i].Input, copied[i].Output, overwrite: true);
            ExportProgress(run, i + 1);
        }
        if (encoded.Count > 0)
            await _encoder.EncodeAsync(await LevelledAsync(plan, encoded, cancellation).ConfigureAwait(false), plan.Spec, done => ExportProgress(run, copied.Count + done),
                cancellation).ConfigureAwait(false);
        var hashes = jobs.ToDictionary(j => j.Output, j => FileSha(j.Output) ?? throw new ClipperException(ErrorCodes.ExportFailed, $"{j.Output} was not written"),
            StringComparer.OrdinalIgnoreCase);
        cancellation.ThrowIfCancellationRequested();
        // The files may have been opened while they were encoded.
        RequireFree(touched);
        // A recorded file of a clip still exported that the user changed is not lost: it goes to the Recycle Bin first (review 8).
        var edited = writing.Where(f => f.Previous is { } old && string.Equals(old.File, f.File, StringComparison.OrdinalIgnoreCase)
                                        && File.Exists(Path.Combine(destination, f.File)) && FileSha(Path.Combine(destination, f.File)) is { } now && now != old.FileSha256)
            .Select(f => Path.Combine(destination, f.File)).ToList();
        lock (_sync) ProjectStore.WriteSetting(projectFolder, JournalKey + plan.FolderKey, JsonSerializer.Serialize(writing.Select(f => f.File).ToList()));

        // From here the folder changes; nothing cancels it any more, and a failure is «incomplete».
        try
        {
            RecycleExported(destination, edited);
            var records = new List<ExportFileRecord>();
            var renamedAway = new List<(string Path, string Sha)>();
            var entries = new List<CatalogEntry>();
            long bytes = 0;
            foreach (var file in plan.Files)
            {
                var final = Path.Combine(destination, file.File);
                var sha = file.Previous?.FileSha256 ?? "";
                if (file.Action != PlannedAction.Same)
                {
                    var temp = Path.Combine(destination, "." + file.File + ".clipper-tmp");
                    sha = hashes[temp];
                    File.Move(temp, final, overwrite: true);
                    temporary.Remove(temp);
                    if (file.Previous is { } old && !string.Equals(old.File, file.File, StringComparison.OrdinalIgnoreCase))
                        renamedAway.Add((Path.Combine(destination, old.File), old.FileSha256));
                }
                bytes += new FileInfo(final).Length;
                var entry = file.Entry with { Sha256 = sha };
                entries.Add(entry);
                records.Add(new ExportFileRecord(file.Clip.Id, file.Voice.Id, file.Category.Id, file.Number, file.File, file.Clip.Sha256, file.Encoding, sha,
                    JsonSerializer.Serialize(entry, CatalogWriter.EntryJson)));
            }
            foreach (var other in plan.Others)
            {
                records.Add(other);
                try { entries.Add(JsonSerializer.Deserialize<CatalogEntry>(other.Entry, CatalogWriter.EntryJson)!); }
                catch (JsonException) { }
            }
            entries.Sort((a, b) => string.CompareOrdinal(a.File, b.File));
            var language = _app.Get(AppStore.KeyLanguage) ?? Languages.English;
            temporary.AddRange(catalogs.Select(c => c + ".clipper-tmp"));
            WriteReplacing(catalogs[0], CatalogWriter.Json(plan.ProjectName, plan.Profile!.Name, plan.Spec, _time.GetUtcNow(), entries));
            WriteReplacing(catalogs[1], CatalogWriter.Csv(entries, language));

            // Only files whose content is still what Clipper wrote go (review 8).
            var recycle = plan.Removed.Select(r => (Path: Path.Combine(destination, r.File), Sha: r.FileSha256)).Concat(renamedAway)
                .Where(f => File.Exists(f.Path) && FileSha(f.Path) == f.Sha).Select(f => f.Path).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            RecycleExported(destination, recycle);
            foreach (var kept in plan.Untouched)
                SafeLog(DiagnosticLevels.Warning, EventCodes.ExportFileUntouched, ClipperException.Arg("path", Path.Combine(destination, kept.File)));
            return (records, bytes);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            throw new ClipperException(ErrorCodes.ExportIncomplete, ex.ToString(), ClipperException.Arg("path", destination), ex);
        }
    }

    static void WriteReplacing(string path, byte[] bytes)
    {
        var temp = path + ".clipper-tmp";
        File.WriteAllBytes(temp, bytes);
        File.Move(temp, path, overwrite: true);
    }

    /// <summary>Files of an earlier export go to the Recycle Bin (D118). On a volume without one they are deleted: they
    /// are copies Clipper can write again. A failure is recorded and never fails the export.</summary>
    void RecycleExported(string folder, IReadOnlyList<string> files)
    {
        if (files.Count == 0) return;
        try
        {
            var size = files.Sum(f => new FileInfo(f).Length);
            if (!_recycleBin.Check(folder, size).Fits) foreach (var file in files) File.Delete(file);
            else
                try { _recycleBin.RecycleFiles(files); }
                // S9: the shell would have deleted them permanently: copies Clipper can write again, deleted as on a volume without a Bin.
                catch (ClipperException ex) when (ex.Code == ErrorCodes.RecycleBinUnavailable) { foreach (var file in files) File.Delete(file); }
        }
        catch (Exception ex) when (ex is ClipperException or IOException or UnauthorizedAccessException)
        {
            SafeLog(DiagnosticLevels.Warning, ErrorCodes.ExportFailed, ClipperException.Arg("path", folder), $"old export files left: {ex.Message}");
        }
    }

    /// <summary>A .cvo (D23, D27, D46, D116, D121): every active category as a Voiceline, its published clips of the
    /// character as variants in Overlay's Opus (D45), with the project's cover (D254), packed as Overlay reads it. The previous .cvo is set aside, the new
    /// one put in place, and only then the old one goes to the Recycle Bin (review 7).</summary>
    async Task<(IReadOnlyList<ExportFileRecord> Records, long Bytes)> RunCvoAsync(string projectFolder, ExportPlan plan, ExportRunDto run,
        List<string> temporary, CancellationToken cancellation)
    {
        var work = Path.Combine(_exportWork, Guid.NewGuid().ToString("N"));
        temporary.Add(work);
        Directory.CreateDirectory(work);
        var jobs = plan.Files.Select((f, i) => ToneJob(f, Path.Combine(work, i.ToString(CultureInfo.InvariantCulture) + ".opus"), plan.Spec.Level)).ToList();
        if (!_encoder.Ready) throw new ClipperException(ErrorCodes.ExportToolsMissing, "FFmpeg is not installed");
        jobs = await LevelledAsync(plan, jobs, cancellation).ConfigureAwait(false);
        await _encoder.EncodeAsync(jobs, plan.Spec, done => ExportProgress(run, done), cancellation).ConfigureAwait(false);
        var opus = plan.Files.Select((f, i) => (File: f, Path: jobs[i].Output)).ToDictionary(x => x.File, x => x.Path);
        var voicelines = plan.Voicelines.Select(v => new CvoVoiceline(v.Category.Name,
            v.Files.Select(f => new CvoVariant(f.File, opus[f])).ToList())).ToList();
        try { Directory.CreateDirectory(plan.Destination); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ClipperException(ErrorCodes.ExportFolderUnavailable, ex.Message, ClipperException.Arg("path", plan.Destination), ex);
        }
        SweepTemporary(plan.Destination);
        var final = Path.Combine(plan.Destination, plan.CvoFile!);
        RequireFree([final]);
        var temp = Path.Combine(plan.Destination, "." + plan.CvoFile + "." + Guid.NewGuid().ToString("N")[..8] + ".clipper-tmp");
        temporary.Add(temp);
        await CvoWriter.WriteAsync(temp, CvoWriter.ProfileName(plan.Voice!.Name, plan.ProjectName), plan.Voice.Name, voicelines, CoverForExport(projectFolder),
            cancellation).ConfigureAwait(false);
        cancellation.ThrowIfCancellationRequested();
        string? aside = null;
        if (File.Exists(final))
        {
            aside = Path.Combine(plan.Destination, "." + plan.CvoFile + ".old-" + Guid.NewGuid().ToString("N")[..8] + ".clipper-tmp");
            File.Move(final, aside);
        }
        try { File.Move(temp, final); }
        catch
        {
            if (aside is not null) File.Move(aside, final);
            throw;
        }
        temporary.Remove(temp);
        if (aside is not null) RecycleExported(plan.Destination, [aside]);
        var records = plan.Files.Select(f => new ExportFileRecord(f.Clip.Id, f.Voice.Id, f.Category.Id, f.Number, f.File, f.Clip.Sha256, f.Encoding,
            FileSha(opus[f]) ?? "", "")).Concat(plan.Others).ToList();
        return (records, new FileInfo(final).Length);
    }

    /// <summary>Stops a running export when the Host ends.</summary>
    async Task StopExportsAsync()
    {
        Task? task;
        lock (_exportSync)
        {
            _exportCancel?.Cancel();
            task = _exportTask;
        }
        if (task is null) return;
        try { await task.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false); }
        catch (Exception ex) when (ex is TimeoutException or OperationCanceledException) { }
    }
}
