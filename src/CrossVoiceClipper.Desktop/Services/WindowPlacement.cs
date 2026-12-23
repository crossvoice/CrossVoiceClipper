using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace CrossVoiceClipper.Desktop.Services;

/// <summary>The vertical window (D284): Clipper reopens with the size, position and monitor its window had, maximized if it
/// was, as Overlay does. With nothing kept, or when the kept place is on no monitor now, it opens at its own size, maximized when that does
/// not fit the monitor's work area. Windows' own placement keeps the normal position in its monitor's pixels, so another DPI or another
/// arrangement of monitors is Windows' to adapt. The place is written half a second after each change, since Clipper can end by
/// <see cref="Application.Shutdown()"/>, where a window does not always get to save on closing.</summary>
public static class WindowPlacement
{
    const string Left = "windowLeft", Top = "windowTop", Right = "windowRight", Bottom = "windowBottom", Maximized = "windowMaximized";

    public static void Attach(Window window)
    {
        var save = new DispatcherTimer(DispatcherPriority.Background, window.Dispatcher) { Interval = TimeSpan.FromMilliseconds(500) };
        save.Tick += (_, _) => { save.Stop(); Save(window); };
        void Later(object? sender, EventArgs e) { if (window.IsLoaded) { save.Stop(); save.Start(); } }
        window.SourceInitialized += (_, _) => Restore(window);
        window.LocationChanged += Later;
        window.SizeChanged += (s, e) => Later(s, e);
        window.StateChanged += Later;
    }

    static void Restore(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;
        if (Kept() is { } kept && MonitorFromRect(ref kept.Normal, MonitorDefaultToNull) != IntPtr.Zero)
        {
            var placement = new WindowPlacementData { Length = Marshal.SizeOf<WindowPlacementData>(), ShowCmd = ShowNormal, NormalPosition = kept.Normal };
            if (SetWindowPlacement(hwnd, ref placement)) { if (kept.Maximized) window.WindowState = WindowState.Maximized; return; }
        }
        // First start, or the kept monitor is gone: the window's own size, maximized when it does not fit.
        var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info) || !GetWindowRect(hwnd, out var rect)) return;
        if (rect.Width > info.Work.Width || rect.Height > info.Work.Height) window.WindowState = WindowState.Maximized;
    }

    /// <summary>V3 (247): the work area of the monitor a window is on, in its device-independent units; null before it has a handle.</summary>
    public static System.Windows.Rect? WorkArea(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return null;
        var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info)) return null;
        var dpi = System.Windows.Media.VisualTreeHelper.GetDpi(window);
        return new System.Windows.Rect(info.Work.Left / dpi.DpiScaleX, info.Work.Top / dpi.DpiScaleY, info.Work.Width / dpi.DpiScaleX, info.Work.Height / dpi.DpiScaleY);
    }

    static void Save(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero || window.WindowState == WindowState.Minimized) return;
        var placement = new WindowPlacementData { Length = Marshal.SizeOf<WindowPlacementData>() };
        if (!GetWindowPlacement(hwnd, ref placement) || placement.NormalPosition.Width <= 0 || placement.NormalPosition.Height <= 0) return;
        DesktopPreferences.WriteNumber(Left, placement.NormalPosition.Left);
        DesktopPreferences.WriteNumber(Top, placement.NormalPosition.Top);
        DesktopPreferences.WriteNumber(Right, placement.NormalPosition.Right);
        DesktopPreferences.WriteNumber(Bottom, placement.NormalPosition.Bottom);
        DesktopPreferences.WriteNumber(Maximized, window.WindowState == WindowState.Maximized ? 1 : 0);
    }

    static (Rect Normal, bool Maximized)? Kept()
    {
        if (DesktopPreferences.ReadNumber(Left) is not double left || DesktopPreferences.ReadNumber(Top) is not double top
            || DesktopPreferences.ReadNumber(Right) is not double right || DesktopPreferences.ReadNumber(Bottom) is not double bottom
            || right - left < 200 || bottom - top < 200)
            return null;
        return (new Rect { Left = (int)left, Top = (int)top, Right = (int)right, Bottom = (int)bottom }, DesktopPreferences.ReadNumber(Maximized) is 1);
    }

    const int ShowNormal = 1, MonitorDefaultToNull = 0, MonitorDefaultToNearest = 2;

    [StructLayout(LayoutKind.Sequential)]
    struct Rect
    {
        public int Left, Top, Right, Bottom;
        public readonly int Width => Right - Left;
        public readonly int Height => Bottom - Top;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Point { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    struct WindowPlacementData
    {
        public int Length, Flags, ShowCmd;
        public Point MinPosition, MaxPosition;
        public Rect NormalPosition;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MonitorInfo
    {
        public int Size;
        public Rect Monitor, Work;
        public int Flags;
    }

    [DllImport("user32.dll")] static extern bool GetWindowPlacement(IntPtr hwnd, ref WindowPlacementData placement);
    [DllImport("user32.dll")] static extern bool SetWindowPlacement(IntPtr hwnd, ref WindowPlacementData placement);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromRect(ref Rect rect, int flags);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr hwnd, int flags);
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);
}
