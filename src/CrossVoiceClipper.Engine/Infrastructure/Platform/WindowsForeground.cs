using System.Runtime.InteropServices;
using System.Text;

namespace CrossVoiceClipper.Engine.Infrastructure.Platform;

/// <summary>L3.6 (my check): a folder the web client asks the Host to open in Explorer opened behind the browser, since the Host is not
/// the foreground process and Windows' foreground lock keeps a new window back. The Host notes Explorer's folder windows before it starts
/// Explorer, waits up to a few seconds for a new one, and brings it to the front by joining the foreground window's input for a moment.
/// The WPF app opens folders itself, as the foreground process, and does not use this.</summary>
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
internal static class WindowsForeground
{
    const string ExplorerWindowClass = "CabinetWClass";
    static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

    /// <summary>The Explorer folder windows open now.</summary>
    public static HashSet<IntPtr> ExplorerWindows()
    {
        var found = new HashSet<IntPtr>();
        EnumWindows((window, _) =>
        {
            if (IsWindowVisible(window) && ClassOf(window) == ExplorerWindowClass) found.Add(window);
            return true;
        }, IntPtr.Zero);
        return found;
    }

    /// <summary>Brings the first Explorer folder window not in <paramref name="before"/> to the front, once it shows; nothing when none
    /// shows in time. Runs in the background and never throws.</summary>
    public static void RaiseNewExplorerWindow(HashSet<IntPtr> before) => _ = Task.Run(async () =>
    {
        try
        {
            var until = DateTime.UtcNow + Wait;
            while (DateTime.UtcNow < until)
            {
                await Task.Delay(100).ConfigureAwait(false);
                var fresh = ExplorerWindows().FirstOrDefault(w => !before.Contains(w));
                if (fresh == IntPtr.Zero) continue;
                Raise(fresh);
                return;
            }
        }
        catch (Exception ex) when (ex is ExternalException or EntryPointNotFoundException or DllNotFoundException) { }
    });

    static void Raise(IntPtr window)
    {
        if (IsIconic(window)) ShowWindow(window, SwRestore);
        var foreground = GetForegroundWindow();
        var foregroundThread = foreground == IntPtr.Zero ? 0u : GetWindowThreadProcessId(foreground, out _);
        var own = GetCurrentThreadId();
        var attached = foregroundThread != 0 && foregroundThread != own && AttachThreadInput(own, foregroundThread, true);
        try
        {
            BringWindowToTop(window);
            SetForegroundWindow(window);
        }
        finally
        {
            if (attached) AttachThreadInput(own, foregroundThread, false);
        }
    }

    static string ClassOf(IntPtr window)
    {
        var name = new StringBuilder(64);
        return GetClassName(window, name, name.Capacity) > 0 ? name.ToString() : "";
    }

    const int SwRestore = 9;

    delegate bool EnumWindowsProc(IntPtr window, IntPtr parameter);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool EnumWindows(EnumWindowsProc callback, IntPtr parameter);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetClassName(IntPtr window, StringBuilder name, int capacity);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool IsIconic(IntPtr window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool ShowWindow(IntPtr window, int command);

    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);

    [DllImport("kernel32.dll")]
    static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool AttachThreadInput(uint attach, uint attachTo, [MarshalAs(UnmanagedType.Bool)] bool join);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool BringWindowToTop(IntPtr window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool SetForegroundWindow(IntPtr window);
}
