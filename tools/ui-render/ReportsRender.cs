using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.UiRender;

/// <summary>«Incidencias» with its count and the diagnostics window's «Informar en GitHub» (101 A), the text it copies (121 B, S11.4b)
/// and the version notice in the caption (103 A), in Spanish and English. Nothing reaches the network. Problems go to problems.txt and
/// make the run fail.</summary>
sealed partial class Renderer
{
    public async Task<int> RunReportsAsync()
    {
        Directory.CreateDirectory(output);
        var data = Path.Combine(_temp, "data");
        _data = data;
        // The Desktop's small preferences (the count's «seen» moment) go to this run's folder, never to a real one.
        Environment.SetEnvironmentVariable("CROSSVOICE_CLIPPER_DATA", data);
        var bindings = new BindingErrors();
        PresentationTraceSources.DataBindingSource.Listeners.Add(bindings);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        var library = Path.Combine(_temp, "Biblioteca");
        _connection = new HostConnection(data);
        var host = HostApp.Build(new ClipperHostOptions
        {
            PipeName = _connection.PipeName,
            Engine = new EngineOptions
            {
                DataDirectory = data,
                Models = new ModelsOptions { ResumeOnStart = false },
                Reports = new ReportsOptions { OperatingSystem = "Windows 11 Pro 24H2 (26100)" },
            },
        });
        await host.StartAsync();
        try
        {
            await Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, library));
            Loc.Instance.SetLanguage(Languages.Spanish);
            var project = await Client.CreateProjectAsync("Mandalorian", "game-communication");
            var originals = Path.Combine(_temp, "Originales", "Temporada 2");
            var now = DateTimeOffset.UtcNow;
            await Client.ReportAsync(
            [
                new(now.AddDays(-1), DiagnosticLevels.Error, ErrorCodes.ModelsLlmLoadFailed, new Dictionary<string, string> { ["reason"] = "start" },
                    "llama-server exited before it was ready: out of memory allocating 18.2 GB", "host"),
                new(now.AddMinutes(-40), DiagnosticLevels.Warning, EventCodes.SourceOriginLost,
                    new Dictionary<string, string> { ["name"] = "Temporada 2", ["path"] = originals, ["project"] = project.Id.ToString("D") }, null, "host"),
                new(now.AddMinutes(-12), DiagnosticLevels.Info, EventCodes.ExtractionStarted, new Dictionary<string, string> { ["name"] = "Mandalorian" }, null, "host"),
                new(now.AddMinutes(-3), DiagnosticLevels.Warning, EventCodes.TranslationFailed, new Dictionary<string, string> { ["name"] = "S01E03.mkv" },
                    "System.Net.Http.HttpRequestException: llama-server answered 500", "host"),
                new(now.AddMinutes(-2), DiagnosticLevels.Error, ErrorCodes.ExtractionFailed, new Dictionary<string, string> { ["name"] = "S01E03.mkv", ["reason"] = "llm" },
                    "llama-server answered 500: {\"error\":\"…I can bring you in warm, or I can bring you cold…\"}", "host"),
                new(now.AddMinutes(-1), DiagnosticLevels.Error, ErrorCodes.StorageFailed, new Dictionary<string, string> { ["path"] = Path.Combine(library, "Mandalorian") },
                    "SQLite Error 5: 'database is locked'. " + Path.Combine(library, "Mandalorian", "clipper-project.db"), "desktop"),
            ]);
            _shell = new ShellViewModel(_connection, new Dialogs());
            Attach(new MainWindow { DataContext = _shell });

            foreach (var language in new[] { Languages.Spanish, Languages.English })
            {
                await Client.SetLanguageAsync(language);
                Loc.Instance.SetLanguage(language);
                await _shell.OpenProjectAsync(await Client.ProjectAsync(project.Id));
                await Settle(800);

                // 101 A: «Incidencias» with the errors since the window was last opened (never opened here: the last 7 days).
                await RefreshIssuesAsync();
                if (_shell.IssuesCount != 3) _problems.Add($"101A ({language}): {_shell.IssuesCount} new errors, 3 expected");
                Shot($"101A-incidencias-{language}");
                var diagnostics = new DiagnosticsWindow(_shell);
                await ShotDialogAsync($"101A-diagnostico-github-{language}", diagnostics, 2000);

                // 121 B: the text «Informar en GitHub» copies, with names and paths replaced and a tool's text left out.
                var window = new ReportWindow(_shell);
                var (frame, source) = HostWindow(window, 800);
                try
                {
                    window.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent, window));
                    await Settle(1500);
                    var text = window.Model.Text;
                    if (!window.Model.CanCopy || text.Length == 0) { _problems.Add($"121B ({language}): no text ({window.Model.Error?.Code})"); continue; }
                    foreach (var leak in new[] { "warm", "Temporada 2", "S01E03", library, Environment.UserName })
                        if (text.Contains(leak, StringComparison.OrdinalIgnoreCase)) _problems.Add($"121B ({language}): the text holds «{leak}»");
                    foreach (var expected in new[] { "### Diagnostics", "extraction.failed", "‹file ", "‹a tool's text, left out›", "Windows 11 Pro 24H2 (26100)" })
                        if (!text.Contains(expected, StringComparison.Ordinal)) _problems.Add($"121B ({language}): the text lacks «{expected}»");
                    Shot($"121B-github-{language}", frame);
                    File.WriteAllText(Path.Combine(output, $"issue-text-{language}.md"), text);
                }
                finally { source.Dispose(); }

                // 103 A: the version notice, read from a test release file as the candidate reads it.
                var release = Path.Combine(_temp, "latest.json");
                // L1: the test release is always the minor version after this build's (0.11.0 gives 0.12.0), so it stays newer.
                var current = Version.Parse(AppVersion.Current);
                var tag = $"v{current.Major}.{current.Minor + 1}.0";
                File.WriteAllText(release, $"{{\"tag_name\":\"{tag}\",\"html_url\":\"https://github.com/crossvoice/clipper/releases/tag/{tag}\",\"draft\":false,\"prerelease\":false}}");
                var result = await UpdateCheck.CheckAsync(AppVersion.Current, UpdateCheck.Source(release)!);
                if (!result.Newer) _problems.Add($"103A ({language}): the test release is not newer ({result.Outcome})");
                _shell.ShowUpdate(result.Latest ?? "?", result.Page);
                await Settle(400);
                Shot($"103A-aviso-version-{language}");
            }
        }
        finally
        {
            _source?.Dispose();
            await host.StopAsync();
            await host.DisposeAsync();
            PresentationTraceSources.DataBindingSource.Listeners.Remove(bindings);
            try { Directory.Delete(_temp, recursive: true); } catch (IOException) { }
        }
        _problems.AddRange(bindings.Errors.Distinct().Select(e => "binding: " + e));
        File.WriteAllLines(Path.Combine(output, "problems.txt"), _problems);
        foreach (var problem in _problems) Console.WriteLine("PROBLEM " + problem);
        return _problems.Count == 0 ? 0 : 1;
    }

    // The count next to «Incidencias», as the shell refreshes it after a diagnostics event.
    async Task RefreshIssuesAsync()
    {
        var method = typeof(ShellViewModel).GetMethod("RefreshIssuesAsync", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        await (Task)method.Invoke(_shell, null)!;
        await Settle(300);
    }

    /// <summary>A window's content in a never-shown HwndSource of its own size, kept for several shots.</summary>
    (FrameworkElement Frame, HwndSource Source) HostWindow(Window window, double height)
    {
        var content = (FrameworkElement)window.Content;
        window.Content = null;
        var frame = new Border { Width = window.Width, Height = height, Child = content, DataContext = window.DataContext };
        frame.SetResourceReference(Border.BackgroundProperty, "Clipper.Window");
        frame.SetResourceReference(TextElement.FontFamilyProperty, "Clipper.Font");
        var source = new HwndSource(new HwndSourceParameters("clipper-ui-render-report") { Width = (int)window.Width, Height = (int)height, PositionX = -30000, PositionY = -30000, WindowStyle = WsPopup })
        {
            RootVisual = frame,
            SizeToContent = SizeToContent.Manual,
        };
        return (frame, source);
    }
}
