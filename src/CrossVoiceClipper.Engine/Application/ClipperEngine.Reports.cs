using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Diagnostics;
using CrossVoiceClipper.Engine.Infrastructure.Reports;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using Microsoft.Win32;

namespace CrossVoiceClipper.Engine.Application;

public sealed class ReportsOptions
{
    /// <summary>Where reports go: CrossVoice Overlay's reporting service by default (D47). The Host takes another one from
    /// «CROSSVOICE_CLIPPER_REPORTS_ADDRESS» for fixtures and my checks.</summary>
    public Uri? Endpoint { get; init; }
    internal HttpMessageHandler? Handler { get; init; }
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);
    /// <summary>The OS a report names (Windows' version, or the Linux distribution and kernel); read from the system when
    /// null.</summary>
    public string? OperatingSystem { get; init; }
}

/// <summary>Slice S10, error reports (D33, D47, D134, D135, D138): a report is gathered as a draft (what it will carry, with
/// names and paths replaced), shown whole, and sent only when the user says so, exactly as shown. Never audio,
/// transcripts or voice profiles; a detail a tool wrote is left out.</summary>
public sealed partial class ClipperEngine
{
    readonly object _reportsSync = new();
    readonly Dictionary<Guid, ReportDraft> _drafts = [];
    ReportsOptions _reports = null!;
    static readonly TimeSpan DraftLifetime = TimeSpan.FromHours(1);
    /// <summary>The bytes a draft's events may take, leaving room for the user's text and the rest of the report.</summary>
    internal static long ReportBudget { get; set; } = 900_000;
    const int DraftsKept = 8;

    sealed class ReportDraft(ReportPreviewDto preview, DateTimeOffset created)
    {
        public ReportPreviewDto Preview { get; } = preview;
        public DateTimeOffset Created { get; } = created;
        // The bytes built for the last fields sent: an unchanged retry sends the same bytes with the same id.
        public string? Fingerprint { get; set; }
        public byte[]? Bytes { get; set; }
        public Guid ClientDraftId { get; set; }
        public bool Sending { get; set; }
    }

    void InitializeReports(EngineOptions options) => _reports = options.Reports;

    /// <summary>This Clipper's version, as reports name it.</summary>
    public static string ClipperVersion { get; } =
        typeof(ClipperEngine).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

    /// <summary>Gathers what a report will carry besides what the user writes, as a draft (D138 points 3–5).</summary>
    public ReportPreviewDto PreviewReport(ReportPreviewRequest request)
    {
        var language = Languages.IsSupported(request.Language) ? request.Language : Languages.English;
        var redactor = Redactor(request.Words ?? new Dictionary<string, string>());
        var now = _time.GetUtcNow();
        var cutoff = now.AddDays(-DiagnosticsStore.RetentionDays);
        var chosen = _diagnostics.Read(int.MaxValue)
            .Where(e => e.Time >= cutoff && e.Level is DiagnosticLevels.Error or DiagnosticLevels.Warning).ToList();
        // Within a report's size limit: each event counts its data and detail plus room for its English title and help; the
        // newest go first, so what the form shows is exactly what is sent (review of S10).
        var events = new List<ReportEventDto>();
        long budget = ReportBudget;
        foreach (var e in chosen.Take(ReportCatalog.MaxEvents))
        {
            var args = redactor.Args(e.Code, e.Args ?? new Dictionary<string, string>());
            var detail = redactor.Detail(e.Code, e.Detail, e.Args ?? new Dictionary<string, string>(), out var removed);
            // Twice the data and detail: JSON writes each backslash of a path as two.
            var cost = 2L * (Encoding.UTF8.GetByteCount(e.Code) + Encoding.UTF8.GetByteCount(detail ?? "") + args.Sum(a => Encoding.UTF8.GetByteCount(a.Key + a.Value) + 8)) + 1400;
            if (cost > budget) break;
            budget -= cost;
            events.Add(new ReportEventDto(e.Time, e.Level, e.Code, args, detail, removed));
        }
        var preview = new ReportPreviewDto(Guid.NewGuid(), SystemFacts(language), events,
            chosen.Count(e => e.Level == DiagnosticLevels.Error), chosen.Count(e => e.Level == DiagnosticLevels.Warning));
        lock (_reportsSync)
        {
            PruneDrafts(now);
            _drafts[preview.DraftId] = new ReportDraft(preview, now);
        }
        return preview;
    }

    /// <summary>Sends a draft with what the user wrote (D138 points 2, 5, 6, 8). The report goes only from here, on the
    /// user's «Enviar informe»; nothing retries it.</summary>
    public async Task<ReportSentDto> SendReportAsync(ReportSendRequest request, CancellationToken cancellation)
    {
        if (request.Type is not (ReportCatalog.Technical or ReportCatalog.Suggestion)) throw Invalid("type");
        if (!ReportCatalog.AreasOf(request.Type).Contains(request.Area ?? "")) throw Invalid("area");
        // Cleaned first and trimmed after: a text of only refused characters and spaces is empty (the service's
        // «description_required»).
        var text = ReportRedactor.Sanitize(request.Text ?? "").Trim();
        if (text.Length == 0 || text.Length > ReportCatalog.MaxText) throw Invalid("text");
        var contact = string.IsNullOrWhiteSpace(request.Contact) ? null : request.Contact.Trim();
        if (contact is not null && !ValidContact(contact)) throw Invalid("contact");
        ReportDraft draft;
        byte[] bytes;
        Guid clientDraftId;
        lock (_reportsSync)
        {
            PruneDrafts(_time.GetUtcNow());
            if (!_drafts.TryGetValue(request.DraftId, out draft!)) throw new ClipperException(ErrorCodes.ReportDraftExpired, request.DraftId.ToString("D"));
            if (request.Texts is null || request.Texts.Count != draft.Preview.Events.Count || request.Texts.Any(t => t is null)) throw Invalid("texts");
            if (draft.Sending) throw new ClipperException(ErrorCodes.InvalidRequest, "this report is being sent");
            var fingerprint = Fingerprint(request, text, contact);
            if (draft.Fingerprint != fingerprint || draft.Bytes is null)
            {
                draft.ClientDraftId = Guid.NewGuid();
                draft.Bytes = ReportWire.Build(draft.ClientDraftId, _time.GetUtcNow(), draft.Preview, request, text, contact);
                draft.Fingerprint = fingerprint;
            }
            bytes = draft.Bytes;
            clientDraftId = draft.ClientDraftId;
            draft.Sending = true;
        }
        ReportReceipt receipt;
        try
        {
            var sender = new ReportSender(_reports.Endpoint ?? ReportSender.DefaultEndpoint, _reports.Handler, _reports.Timeout);
            receipt = await sender.SendAsync(bytes, clientDraftId, ClipperVersion, cancellation).ConfigureAwait(false);
        }
        finally
        {
            lock (_reportsSync) draft.Sending = false;
        }
        var sent = new ReportSentDto(_time.GetUtcNow(), request.Type, request.Area!, Excerpt(text), receipt.Reference);
        lock (_sync)
        {
            try
            {
                var list = ReadSent().Prepend(sent).Take(ReportCatalog.SentKept).ToList();
                _app.Set((AppStore.KeyReportsSent, JsonSerializer.Serialize(list, SentJson)));
            }
            catch (ClipperException ex)
            {
                // The report arrived; only this PC's list could not be written.
                Log(DiagnosticLevels.Warning, ex.Code, ex.Args, ex.Detail);
            }
        }
        lock (_reportsSync) _drafts.Remove(request.DraftId);
        Log(DiagnosticLevels.Info, EventCodes.ReportSent, ClipperException.Arg("reference", receipt.Reference ?? ""));
        return sent;
    }

    /// <summary>The reports sent from this PC, newest first (sheet 104 case 3).</summary>
    public IReadOnlyList<ReportSentDto> SentReports()
    {
        lock (_sync) return ReadSent();
    }

    /// <summary>The errors recorded after <paramref name="since"/>: the count next to «Incidencias» (101 A, point 1).</summary>
    public int CountErrorsSince(DateTimeOffset since)
    {
        var cutoff = _time.GetUtcNow().AddDays(-DiagnosticsStore.RetentionDays);
        if (since < cutoff) since = cutoff;
        return _diagnostics.Read(int.MaxValue).Count(e => e.Level == DiagnosticLevels.Error && e.Time > since);
    }

    static readonly JsonSerializerOptions SentJson = new(JsonSerializerDefaults.Web);

    List<ReportSentDto> ReadSent()
    {
        var json = _app.Get(AppStore.KeyReportsSent);
        if (string.IsNullOrEmpty(json)) return [];
        try { return JsonSerializer.Deserialize<List<ReportSentDto>>(json, SentJson) ?? []; }
        catch (JsonException) { return []; }
    }

    void PruneDrafts(DateTimeOffset now)
    {
        foreach (var old in _drafts.Where(d => !d.Value.Sending && now - d.Value.Created > DraftLifetime).Select(d => d.Key).ToList()) _drafts.Remove(old);
        foreach (var extra in _drafts.Where(d => !d.Value.Sending).OrderByDescending(d => d.Value.Created).Skip(DraftsKept - 1).Select(d => d.Key).ToList())
            _drafts.Remove(extra);
    }

    static ClipperException Invalid(string reason) => new(ErrorCodes.ReportInvalid, reason, ClipperException.Arg("reason", reason));

    static string Fingerprint(ReportSendRequest request, string text, string? contact) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { request.Type, request.Area, text, contact, request.Texts })));

    static string Excerpt(string text)
    {
        return ReportRedactor.Cut(Regex.Replace(text, @"\s+", " ").Trim(), 60);
    }

    // As Overlay's service checks a contact email.
    static bool ValidContact(string contact) => contact.Length <= 254 && Regex.IsMatch(contact,
        @"\A[A-Za-z0-9.!#$%&'*+/=?^_`{|}~-]+@[A-Za-z0-9](?:[A-Za-z0-9.-]{0,251}[A-Za-z0-9])?\.[A-Za-z]{2,63}\z", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    // ------------------------------------------------------------------ what a report knows about the PC

    ReportSystemDto SystemFacts(string language)
    {
        GpuDto? gpu;
        lock (_modelsSync) gpu = _gpu;
        if (gpu is null)
        {
            try { gpu = ShownGpu(Gpus(false)); }
            catch (Exception ex) when (ex is ClipperException or IOException or InvalidOperationException or System.ComponentModel.Win32Exception) { gpu = null; }
        }
        return new ReportSystemDto(ClipperVersion, language, _reports.OperatingSystem ?? SystemName(), gpu?.Name, gpu?.MemoryBytes, gpu?.DriverVersion);
    }

    /// <summary>L1: Windows' name and version from the registry, or the Linux distribution and kernel.</summary>
    static string SystemName() => OperatingSystem.IsWindows() ? WindowsName() : Infrastructure.Platform.LinuxSystem.SystemName();

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    static string WindowsName()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            var product = key?.GetValue("ProductName") as string ?? "Windows";
            var display = key?.GetValue("DisplayVersion") as string;
            var build = key?.GetValue("CurrentBuild") as string;
            // Windows 11 still names itself «Windows 10» in this key; its build says which it is.
            if (int.TryParse(build, out var number) && number >= 22000 && product.StartsWith("Windows 10", StringComparison.Ordinal))
                product = "Windows 11" + product[10..];
            return (product + (display is { Length: > 0 } ? " " + display : "") + (build is { Length: > 0 } ? $" ({build})" : "")).Trim();
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return Environment.OSVersion.VersionString;
        }
    }

    /// <summary>The replacer of one report: the known folders and every name this Clipper knows (projects, sources, files,
    /// characters, templates, categories, export profiles).</summary>
    ReportRedactor Redactor(IReadOnlyDictionary<string, string> words)
    {
        string? root;
        string exportFolder;
        IReadOnlyList<TemplateRow> templates;
        IReadOnlyList<ExportProfileRow> profiles;
        lock (_sync)
        {
            root = ConfiguredRoot();
            exportFolder = ExportFolder().Folder;
            templates = _app.ListTemplates();
            profiles = _app.ListExportProfiles();
        }
        // L1: the known folders as Windows names them (%USERPROFILE%…), or as Linux does ($HOME, XDG's folders).
        var windows = OperatingSystem.IsWindows();
        var roots = new List<(string, string)>
        {
            (root ?? "", "library"),
            (exportFolder, "export"),
            (_dataDirectory, windows ? "%CROSSVOICE_CLIPPER_DATA%" : "$CROSSVOICE_CLIPPER_DATA"),
            (Path.GetTempPath(), windows ? "%TEMP%" : "$TMPDIR"),
            (Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), windows ? "%LOCALAPPDATA%" : "$XDG_DATA_HOME"),
            (Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), windows ? "%APPDATA%" : "$XDG_CONFIG_HOME"),
            (Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), windows ? "%USERPROFILE%" : "$HOME"),
        };
        var names = new List<(string, string)>();
        foreach (var template in templates.Where(t => !t.BuiltIn))
        {
            names.Add((template.Name, "template"));
            foreach (var category in template.Categories) names.Add((category.Name, "category"));
        }
        foreach (var profile in profiles.Where(p => !p.BuiltIn)) names.Add((profile.Name, "profile"));
        if (root is not null && Directory.Exists(root))
        {
            try
            {
                foreach (var project in Scan(root))
                {
                    names.Add((project.Record?.Name ?? project.FolderName, "project"));
                    names.Add((project.FolderName, "project"));
                    if (project.Record is null) continue;
                    try
                    {
                        var sources = ProjectStore.ReadSources(project.Folder);
                        foreach (var source in sources.Sources)
                        {
                            names.Add((source.Name, "source"));
                            if (source.Kind == SourceKind.Link) names.Add((source.Origin, "link"));
                        }
                        foreach (var item in sources.Items) names.Add((item.Name, "file"));
                        foreach (var voice in ProjectStore.ReadVoices(project.Folder, withVectors: false).Voices) names.Add((voice.Name, "character"));
                    }
                    catch (ClipperException) { }
                }
            }
            catch (ClipperException) { }
        }
        return new ReportRedactor(words, roots, names, Environment.UserName, Environment.MachineName);
    }
}
