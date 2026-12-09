using System.Reflection;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Diagnostics;
using CrossVoiceClipper.Engine.Infrastructure.Reports;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using Microsoft.Win32;

namespace CrossVoiceClipper.Engine.Application;

public sealed class ReportsOptions
{
    /// <summary>The OS a report names (Windows' version, or the Linux distribution and kernel); read from the system when
    /// null.</summary>
    public string? OperatingSystem { get; init; }
}

/// <summary>Error reports (S10, D33, D138; S11.4b, D197): what a GitHub issue can carry is gathered here, with names and paths replaced,
/// shown whole, and copied by the client for the user to paste into a new issue. Clipper sends no report anywhere. Never audio,
/// transcripts or voice profiles; a detail a tool wrote is left out.</summary>
public sealed partial class ClipperEngine
{
    ReportsOptions _reports = null!;

    void InitializeReports(EngineOptions options) => _reports = options.Reports;

    /// <summary>This Clipper's version, as reports name it.</summary>
    public static string ClipperVersion { get; } =
        typeof(ClipperEngine).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

    /// <summary>Gathers what a report carries: the PC facts and the errors and warnings of the last 7 days, newest first, at most
    /// <see cref="ReportCatalog.MaxEvents"/>, with names and paths replaced (D138 points 3–4).</summary>
    public ReportPreviewDto PreviewReport(ReportPreviewRequest request)
    {
        var language = Languages.IsSupported(request.Language) ? request.Language : Languages.English;
        var redactor = Redactor(request.Words ?? new Dictionary<string, string>());
        var cutoff = _time.GetUtcNow().AddDays(-DiagnosticsStore.RetentionDays);
        var chosen = _diagnostics.Read(int.MaxValue)
            .Where(e => e.Time >= cutoff && e.Level is DiagnosticLevels.Error or DiagnosticLevels.Warning).ToList();
        var events = new List<ReportEventDto>();
        foreach (var e in chosen.Take(ReportCatalog.MaxEvents))
        {
            var args = redactor.Args(e.Code, e.Args ?? new Dictionary<string, string>());
            var detail = redactor.Detail(e.Code, e.Detail, e.Args ?? new Dictionary<string, string>(), out var removed);
            events.Add(new ReportEventDto(e.Time, e.Level, e.Code, args, detail, removed));
        }
        return new ReportPreviewDto(SystemFacts(language), events,
            chosen.Count(e => e.Level == DiagnosticLevels.Error), chosen.Count(e => e.Level == DiagnosticLevels.Warning));
    }

    /// <summary>The errors recorded after <paramref name="since"/>: the count next to «Incidencias» (101 A, point 1).</summary>
    public int CountErrorsSince(DateTimeOffset since)
    {
        var cutoff = _time.GetUtcNow().AddDays(-DiagnosticsStore.RetentionDays);
        if (since < cutoff) since = cutoff;
        return _diagnostics.Read(int.MaxValue).Count(e => e.Level == DiagnosticLevels.Error && e.Time > since);
    }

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
