using System.Windows;

namespace CrossVoiceClipper.Desktop.Ui;

/// <summary>The vertical window (D284, 242): the shell's steps by the window's width, Overlay's own. From 1400 as it always
/// was; from 1150 a narrower sidebar and margins; under 1150 a bar of icons with each name in its tooltip. Only the width decides. The
/// web client has the same steps in theme.css.</summary>
public static class WindowSteps
{
    public const double Wide = 1400, Compact = 1150, TipShown = 1000;
    public const double MinimumWidth = 720, MinimumHeight = 600;

    public static bool IsCompact(double width) => width < Compact;

    public static double SidebarWidth(double width) => width < Compact ? 64 : width < Wide ? 156 : 180;

    public static Thickness SidebarPadding(double width) => width < Compact ? new(6, 24, 6, 16) : width < Wide ? new(8, 24, 8, 16) : new(14, 24, 14, 16);

    public static Thickness PageMargin(double width) => width < Compact ? new(24, 16, 24, 16) : width < Wide ? new(30, 26, 24, 18) : new(38, 26, 32, 18);

    /// <summary>Under 1000 the footer keeps its status only; its tip would run into it.</summary>
    public static bool ShowsTip(double width) => width >= TipShown;
}
