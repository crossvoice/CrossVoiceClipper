using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>
/// The loading screen (screen 18 B, D59): CrossVoice Overlay's cold-start splash in Clipper's
/// blue, with Clipper's own mark and phrases. It runs on its own UI thread, so the start's work
/// never freezes it. It never owns application state, and a failure inside it is recorded and
/// ignored: the start never waits for or depends on the loading screen.
/// </summary>
internal sealed class StartupSplash
{
    internal const int MessageCount = 30;
    internal static readonly TimeSpan MessageInterval = TimeSpan.FromSeconds(1);
    internal static readonly TimeSpan FadeOut = TimeSpan.FromMilliseconds(150);
    internal static string MessageKey(int index) => $"Splash.Message{index + 1:00}";

    readonly object _gate = new();
    readonly bool _reducedMotion;
    readonly Thread _thread;
    Dispatcher? _dispatcher;
    StartupSplashWindow? _window;
    string _language;
    bool _closeRequested, _closeFade;
    IntPtr _handoff;
    string? _failure;

    StartupSplash(string language, bool reducedMotion)
    {
        _language = language;
        _reducedMotion = reducedMotion;
        _thread = new Thread(Run) { IsBackground = true, Name = "CrossVoice Clipper loading screen" };
        _thread.SetApartmentState(ApartmentState.STA);
    }

    /// <summary>Starts the loading screen and returns at once; null when even its thread cannot
    /// start. The phrases start in <paramref name="language"/>; <see cref="SetLanguage"/> switches
    /// them once the saved language is known.</summary>
    internal static StartupSplash? TryStart(string language)
    {
        try
        {
            var splash = new StartupSplash(language, !SystemParameters.ClientAreaAnimation);
            splash._thread.Start();
            return splash;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return null;
        }
    }

    /// <summary>What went wrong inside the loading screen, if anything, for diagnostics.</summary>
    internal string? Failure => Volatile.Read(ref _failure);

    /// <summary>The next phrases use this language.</summary>
    internal void SetLanguage(string language)
    {
        Dispatcher? owner;
        lock (_gate)
        {
            if (_language == language) return;
            _language = language;
            owner = _window is null ? null : _dispatcher;
        }
        owner?.BeginInvoke(() => _window?.UseLanguage(language));
    }

    /// <summary>Closes the loading screen, fading when animations are on. Safe from any thread,
    /// any number of times. The loading screen holds the foreground on its own thread, so another
    /// thread's window cannot take it: while it is still the foreground window, it hands the
    /// foreground to <paramref name="foregroundTo"/> before closing.</summary>
    internal void Close(bool fade, IntPtr foregroundTo = default)
    {
        Dispatcher? owner;
        lock (_gate)
        {
            if (_closeRequested) return;
            _closeRequested = true;
            _closeFade = fade;
            _handoff = foregroundTo;
            owner = _dispatcher;
        }
        owner?.BeginInvoke(Dismiss);
    }

    /// <summary>Closes once the main window has drawn its first frame, so the hand-over has no
    /// empty gap; <paramref name="fallback"/> bounds the wait.</summary>
    internal void CloseWhenRendered(Window main, TimeSpan fallback)
    {
        EventHandler? rendered = null;
        var timer = new DispatcherTimer(DispatcherPriority.Background, main.Dispatcher) { Interval = fallback };
        void Hand()
        {
            main.ContentRendered -= rendered;
            timer.Stop();
            Close(fade: true, new WindowInteropHelper(main).Handle);
        }
        rendered = (_, _) => Hand();
        timer.Tick += (_, _) => Hand();
        main.ContentRendered += rendered;
        timer.Start();
    }

    void Run()
    {
        var owner = Dispatcher.CurrentDispatcher;
        owner.UnhandledException += (_, e) =>
        {
            e.Handled = true;
            Fail(e.Exception);
            owner.BeginInvokeShutdown(DispatcherPriority.Send);
        };
        try
        {
            lock (_gate)
            {
                if (_closeRequested) return;
                _dispatcher = owner;
            }
            var created = new StartupSplashWindow(_reducedMotion);
            created.Closed += (_, _) => owner.BeginInvokeShutdown(DispatcherPriority.Background);
            string language;
            lock (_gate)
            {
                if (_closeRequested) { created.Close(); return; }
                _window = created;
                language = _language;
            }
            created.StartAnimation(); // before the first frame, so it opens on the logo
            created.StartMessages(language);
            // A Close that arrived while the window was being built must not show it.
            lock (_gate) { if (_closeRequested) { created.Close(); return; } }
            created.Show();
            Dispatcher.Run();
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            Fail(error);
        }
    }

    void Dismiss()
    {
        if (_window is null) { _dispatcher?.BeginInvokeShutdown(DispatcherPriority.Background); return; }
        _window.Dismiss(_closeFade && !_reducedMotion ? FadeOut : TimeSpan.Zero, _handoff);
    }

    void Fail(Exception error)
    {
        Interlocked.CompareExchange(ref _failure, error.GetType().Name + ": " + error.Message, null);
        try { _window?.Close(); }
        catch (Exception cleanup) when (cleanup is not OutOfMemoryException) { }
    }
}

static class SplashNative
{
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool SetForegroundWindow(IntPtr window);
}
