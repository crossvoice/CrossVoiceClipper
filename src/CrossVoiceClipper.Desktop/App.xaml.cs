using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop;

public partial class App : Application
{
    Mutex? _single;
    HostConnection? _host;

    /// <summary>Application data: the application database and diagnostics. The variable
    /// CROSSVOICE_CLIPPER_DATA points it elsewhere, for isolated runs; a relative path is taken from the folder the
    /// Desktop was started in and made absolute, since the Host starts in the Desktop's own folder (my check of s8).</summary>
    public static string DataDirectory { get; } = Path.GetFullPath(
        Environment.GetEnvironmentVariable("CROSSVOICE_CLIPPER_DATA") is { Length: > 0 } chosen ? chosen
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CrossVoiceClipper"));

    /// <summary>How long the browser version may take to stop when it hands the data folder over (its work stops in order, at most
    /// the Host's 20 s).</summary>
    static readonly TimeSpan HandOverLimit = TimeSpan.FromSeconds(30);

    /// <summary>The name of the mutex that keeps one Desktop per data folder.</summary>
    static string SingleName => @"Local\CrossVoiceClipper.Desktop."
        + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(DataDirectory.ToUpperInvariant())))[..16];

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // L2 (D148 point 1): «--web» is the shortcut «CrossVoice Clipper en el navegador»: it opens the web client and exits.
        if (e.Args.Contains("--web"))
        {
            await WebLauncher.RunAsync(this);
            return;
        }
        // One Desktop per data folder: a second start brings the first window forward.
        _single = new Mutex(true, SingleName, out var first);
        if (!first)
        {
            ActivateOtherInstance();
            Shutdown();
            return;
        }

        // S11.1: the saved language from the start (the loading screen, the 122 A notice); Windows' language on a first start.
        Loc.Instance.SetLanguage(SavedLanguage.Read(DataDirectory) ?? Loc.WindowsLanguage());
        // I1: every window in the interface's language, for its fonts' forms and its bindings' numbers.
        Loc.FollowInWindows();
        // L2 (D147, 122 A): one Clipper per data folder; the browser version may have it open.
        if (await ClipperInstance.FindAsync(DataDirectory) is { Client: InstanceClients.Web } openInBrowser)
        {
            // S11.2 (D182): with no tab open, the browser version hands over and its work goes on here; with a tab open it stays there.
            var waiting = StartupSplash.TryStart(Loc.Instance.Language);
            var handedOver = await ClipperInstance.HandOverAsync(openInBrowser, HandOverLimit);
            waiting?.Close(fade: false);
            if (!handedOver)
            {
                WebLauncher.TellOpenInBrowser(this, openInBrowser);
                return;
            }
        }
        _host = new HostConnection(DataDirectory);
        PcmPlayer.FailureRecorder = ex => _host?.Record(DiagnosticLevels.Warning, PlaybackFailedCode, ex.ToString());
        DispatcherUnhandledException += (_, args) =>
        {
            Unexpected(args.Exception);
            // Before the window exists nothing can recover: say so and stop, never stay
            // running without a window. Once it exists, the start shows it whatever happens.
            args.Handled = MainWindow is not null;
            if (!args.Handled) FailStart(args.Exception);
            else TellBackgroundFailure();
        };
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            // Recorded only: a task nobody waited for is found by the finalizer, possibly much later, and may be a harmless
            // call cut short by a Host restart (review of S9), so it shows no banner.
            Unexpected(args.Exception);
            args.SetObserved();
        };

        // The loading screen (screen 18 B) covers the Host's start and the first page's data.
        // Its phrases start in the Windows language and follow the saved one once it is read.
        var splash = StartupSplash.TryStart(Loc.Instance.Language);
        void FollowLanguage(object? sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName == nameof(Loc.Language)) splash?.SetLanguage(Loc.Instance.Language);
        }
        Loc.Instance.PropertyChanged += FollowLanguage;
        MainWindow? window = null;
        try
        {
            var shell = new ShellViewModel(_host, new Dialogs());
            window = new MainWindow { DataContext = shell };
            MainWindow = window;
            // Without a loading screen, the window itself shows the start, as before.
            if (splash is null) window.Show();
            // Becoming available initializes the shell (ShellViewModel.OnAvailability).
            await _host.StartAsync();
            // L2 (122 A): the browser version took the data folder while this one was starting. Another holder (a desktop Host still
            // ending after a crash) shows the Host's banner with Retry instead (review of L2).
            if (_host.LastError?.Code == ErrorCodes.HostDataInUse
                && (_host.LastError.Args.GetValueOrDefault("client") == InstanceClients.Web
                    || await ClipperInstance.FindAsync(DataDirectory) is { Client: InstanceClients.Web }))
            {
                splash?.Close(fade: false);
                window.Hide();
                WebLauncher.TellOpenInBrowser(this, await ClipperInstance.FindAsync(DataDirectory));
                return;
            }
            if (splash is not null) await Task.WhenAny(shell.FirstView, Task.Delay(FirstViewLimit));
        }
        catch (Exception ex) when (window is not null)
        {
            // The window exists: it shows, and the error goes to diagnostics.
            Unexpected(ex);
        }
        catch (Exception ex)
        {
            splash?.Close(fade: false);
            Unexpected(ex);
            FailStart(ex);
            return;
        }
        finally
        {
            Loc.Instance.PropertyChanged -= FollowLanguage;
        }

        if (splash is null) return;
        window.Show();
        splash.CloseWhenRendered(window, TimeSpan.FromSeconds(2));
        if (splash.Failure is { } failure) _host.Record(DiagnosticLevels.Warning, ErrorCodes.Unexpected, "Loading screen: " + failure);
    }

    /// <summary>The longest the loading screen waits for the first page once the Host is up.</summary>
    static readonly TimeSpan FirstViewLimit = TimeSpan.FromSeconds(10);

    /// <summary>Records an unexpected exception: in the Host's diagnostics when it is
    /// reachable, and always in a local file, since the Host may be the thing that failed.</summary>
    /// <summary>S9: a playback that failed, recorded by the Desktop.</summary>
    public const string PlaybackFailedCode = "desktop.playback_failed";

    void Unexpected(Exception ex)
    {
        _host?.Record(DiagnosticLevels.Error, ErrorCodes.Unexpected, ex.ToString());
        try
        {
            var folder = Path.Combine(DataDirectory, "diagnostics");
            Directory.CreateDirectory(folder);
            var log = new FileInfo(Path.Combine(folder, "desktop-errors.log"));
            // Same retention as the diagnostics: start over after 7 days, or past 1 MB.
            if (log.Exists && (log.LastWriteTimeUtc < DateTime.UtcNow.AddDays(-7) || log.Length > 1_000_000)) log.Delete();
            File.AppendAllText(log.FullName, $"{DateTimeOffset.Now:O}{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (Exception logging) when (logging is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>S9 (sheet 93 case 5): a failure outside any action shows the general banner with «Ver diagnóstico»; before
    /// S9 it was only recorded and the user saw nothing.</summary>
    void TellBackgroundFailure()
    {
        if (MainWindow?.DataContext is ShellViewModel shell) shell.ShowBackgroundFailure();
    }

    /// <summary>S9 (sheet 93 case 9): a plain message with the diagnostics folder, never the exception's own text.</summary>
    void FailStart(Exception ex)
    {
        _ = ex;
        MessageBox.Show(Loc.Format("App.StartFailed", ("folder", Path.Combine(DataDirectory, "diagnostics"))),
            Loc.Text("App.Title"), MessageBoxButton.OK, MessageBoxImage.Error);
        Shutdown(1);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();
        _single?.Dispose();
        base.OnExit(e);
    }

    /// <summary>L2: whether a desktop app runs on this data folder (its mutex), for the web launcher (122 A).</summary>
    internal static bool DesktopRunning()
    {
        if (!Mutex.TryOpenExisting(SingleName, out var other)) return false;
        other.Dispose();
        return true;
    }

    internal static void ActivateOtherInstance()
    {
        var current = Process.GetCurrentProcess();
        foreach (var other in Process.GetProcessesByName(current.ProcessName))
        {
            if (other.Id == current.Id || other.MainWindowHandle == IntPtr.Zero) continue;
            ShowWindow(other.MainWindowHandle, 9);
            SetForegroundWindow(other.MainWindowHandle);
            break;
        }
    }

    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window, int command);
}
