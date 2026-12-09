using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Services;

/// <summary>L2 (D147, D148): the Windows side of the web client. <c>CrossVoiceClipper.Desktop.exe --web</c> is the shortcut
/// «CrossVoice Clipper en el navegador»: it opens a new tab of the web Host that has the data folder, or starts one (which opens
/// the browser itself, <c>--open</c>) behind the loading screen, then exits. One Clipper runs per data folder, whichever client
/// (D147 122 A): where the other client has it, a notice says so, with a button to go there.</summary>
static class WebLauncher
{
    /// <summary>How long the web Host may take to start before the launcher gives up.</summary>
    static readonly TimeSpan StartLimit = TimeSpan.FromSeconds(20);

    public static async Task RunAsync(App app)
    {
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        // S11.1: the language the user saved, before any Host runs; Windows' language on a first start.
        Loc.Instance.SetLanguage(SavedLanguage.Read(App.DataDirectory) ?? Loc.WindowsLanguage());
        var data = App.DataDirectory;
        var open = await ClipperInstance.FindAsync(data);
        if (open is { Client: InstanceClients.Web } && await OpenTabAsync(open))
        {
            app.Shutdown();
            return;
        }
        if (open is { Client: InstanceClients.Desktop } || App.DesktopRunning())
        {
            TellOpenInDesktop(app);
            return;
        }
        var splash = StartupSplash.TryStart(Loc.Instance.Language);
        var outcome = await StartAsync(data);
        splash?.Close(fade: false);
        switch (outcome)
        {
            case Outcome.Opened:
                app.Shutdown();
                break;
            case Outcome.DesktopOpen:
                TellOpenInDesktop(app);
                break;
            default:
                MessageBox.Show(Loc.Format("App.StartFailed", ("folder", Path.Combine(data, "diagnostics"))), Loc.Text("App.Title"), MessageBoxButton.OK, MessageBoxImage.Error);
                app.Shutdown(1);
                break;
        }
    }

    enum Outcome { Opened, DesktopOpen, Failed }

    static async Task<bool> OpenTabAsync(InstanceNoteDto note)
    {
        try
        {
            return ClipperInstance.OpenBrowser(await ClipperInstance.RequestLaunchAsync(note));
        }
        catch (HostApiException)
        {
            return false;
        }
    }

    /// <summary>Starts the web Host with <c>--open</c>, without a window, and waits until it has the data folder (it opens the
    /// browser itself), it found another Clipper there, or it failed.</summary>
    static async Task<Outcome> StartAsync(string data)
    {
        Process? process;
        var started = DateTime.UtcNow;
        try
        {
            var info = new ProcessStartInfo(HostConnection.HostPath) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = AppContext.BaseDirectory };
            foreach (var argument in new[] { "--web", "--open", "--data", data }) info.ArgumentList.Add(argument);
            process = Process.Start(info);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or InvalidOperationException)
        {
            return Outcome.Failed;
        }
        if (process is null) return Outcome.Failed;
        using (process)
        {
            while (DateTime.UtcNow - started < StartLimit)
            {
                if (process.HasExited)
                {
                    if (process.ExitCode == 0) return Outcome.Opened;
                    if (process.ExitCode == HostExitCodes.DataInUse) return Outcome.DesktopOpen;
                    var error = StartupError(data, started);
                    return error?.Code == ErrorCodes.HostDataInUse && error.Args.GetValueOrDefault("client") == InstanceClients.Desktop
                        ? Outcome.DesktopOpen : Outcome.Failed;
                }
                if (await ClipperInstance.FindAsync(data) is { Client: InstanceClients.Web } note && note.ProcessId == process.Id) return Outcome.Opened;
                await Task.Delay(200);
            }
        }
        return Outcome.Failed;
    }

    static ApiErrorDto? StartupError(string data, DateTime since)
    {
        try
        {
            var file = new FileInfo(Path.Combine(data, "diagnostics", HostExitCodes.StartupErrorFile));
            if (!file.Exists || file.LastWriteTimeUtc < since.AddSeconds(-1)) return null;
            return JsonSerializer.Deserialize<ApiErrorDto>(File.ReadAllText(file.FullName), HostClient.Json);
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>122 A, from the browser version's shortcut: the desktop app has the data folder.</summary>
    static void TellOpenInDesktop(App app)
    {
        Notice(Loc.Text("Instance.Desktop.Title"), Loc.Text("Instance.Desktop.Text"), Loc.Text("Instance.Desktop.Go"), () =>
        {
            App.ActivateOtherInstance();
            return Task.CompletedTask;
        });
        app.Shutdown();
    }

    /// <summary>122 A, from the desktop app: the browser version has the data folder. «Abrir en el navegador» opens a new tab of
    /// it.</summary>
    public static void TellOpenInBrowser(App app, InstanceNoteDto? note)
    {
        Notice(Loc.Text("Instance.Web.Title"), Loc.Text("Instance.Web.Text"), Loc.Text("Instance.Web.Open"), async () =>
        {
            var current = note is not null && await ClipperInstance.AnswersAsync(note) ? note : await ClipperInstance.FindAsync(App.DataDirectory);
            if (current is not { Client: InstanceClients.Web }
                || !ClipperInstance.OpenBrowser(await ClipperInstance.RequestLaunchAsync(current)))
                throw new HostApiException(new ApiErrorDto(ErrorCodes.HostUnreachable, new Dictionary<string, string>(), "the browser version did not answer"));
        });
        app.Shutdown();
    }

    static void Notice(string title, string text, string action, Func<Task> run)
    {
        var dialog = new ConfirmDialog(Loc.Text("App.Title"), title, text, action, false, run, Loc.Text("Common.Close"))
        {
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            ShowInTaskbar = true,
        };
        dialog.ShowDialog();
    }
}
