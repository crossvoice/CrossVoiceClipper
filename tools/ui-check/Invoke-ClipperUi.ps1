param(
    [Parameter(Mandatory = $true)][string]$Action,
    [int]$ProcessId = 0,
    [string]$Id = '',
    [string]$Text = '',
    [string]$Out = '',
    [string]$WindowName = ''
)
# Visible checks of a running Clipper candidate: user idle time, window capture and UI
# Automation by AutomationId. Windows PowerShell 5.1. See README.md before using it.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing, System.Windows.Forms
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class Native {
  [StructLayout(LayoutKind.Sequential)] public struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }
  [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdc, uint flags);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, System.Text.StringBuilder s, int n);
}
"@

function Get-Root {
    $condition = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ProcessIdProperty, $ProcessId)
    $windows = [System.Windows.Automation.AutomationElement]::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children, $condition)
    if ($WindowName -ne '') {
        foreach ($w in $windows) { if ($w.Current.AutomationId -eq $WindowName) { return $w } }
        throw "window $WindowName not found"
    }
    return $windows[0]
}

function Find([string]$automationId) {
    $condition = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::AutomationIdProperty, $automationId)
    $deadline = (Get-Date).AddSeconds(8)
    while ((Get-Date) -lt $deadline) {
        $condition2 = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ProcessIdProperty, $ProcessId)
        foreach ($w in [System.Windows.Automation.AutomationElement]::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children, $condition2)) {
            $found = $w.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
            if ($found) { return $found }
        }
        Start-Sleep -Milliseconds 200
    }
    throw "element $automationId not found"
}

switch ($Action) {
    'idle' {
        $info = New-Object Native+LASTINPUTINFO
        $info.cbSize = [System.Runtime.InteropServices.Marshal]::SizeOf($info)
        [void][Native]::GetLastInputInfo([ref]$info)
        $idle = ([Environment]::TickCount - $info.dwTime) / 1000
        $title = New-Object System.Text.StringBuilder 256
        [void][Native]::GetWindowText([Native]::GetForegroundWindow(), $title, 256)
        "idle_seconds={0:N0}" -f $idle
        "foreground=$title"
        [System.Windows.Forms.Screen]::AllScreens | ForEach-Object { "screen {0} {1}x{2} primary={3}" -f $_.DeviceName, $_.Bounds.Width, $_.Bounds.Height, $_.Primary }
    }
    'capture' {
        $root = Get-Root
        $handle = [IntPtr]$root.Current.NativeWindowHandle
        $rect = New-Object Native+RECT
        [void][Native]::GetWindowRect($handle, [ref]$rect)
        $width = $rect.Right - $rect.Left; $height = $rect.Bottom - $rect.Top
        $bitmap = New-Object System.Drawing.Bitmap $width, $height
        $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
        $hdc = $graphics.GetHdc()
        [void][Native]::PrintWindow($handle, $hdc, 2)
        $graphics.ReleaseHdc($hdc)
        $bitmap.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
        "saved $Out ${width}x${height}"
    }
    'screen' {
        # Composite capture from the screen (dialogs and the darkened window together).
        $root = Get-Root
        $handle = [IntPtr]$root.Current.NativeWindowHandle
        $rect = New-Object Native+RECT
        [void][Native]::GetWindowRect($handle, [ref]$rect)
        $width = $rect.Right - $rect.Left; $height = $rect.Bottom - $rect.Top
        $bitmap = New-Object System.Drawing.Bitmap $width, $height
        $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
        $graphics.CopyFromScreen($rect.Left, $rect.Top, 0, 0, (New-Object System.Drawing.Size $width, $height))
        $bitmap.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
        "saved $Out ${width}x${height}"
    }
    'click' {
        $element = Find $Id
        $pattern = $element.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern)
        $pattern.Invoke()
        "clicked $Id"
    }
    'select' {
        $element = Find $Id
        $element.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
        "selected $Id"
    }
    'settext' {
        $element = Find $Id
        $element.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($Text)
        "set $Id"
    }
    'combo' {
        $element = Find $Id
        $element.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern).Expand()
        Start-Sleep -Milliseconds 300
        $condition = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, $Text)
        $item = $element.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
        if (-not $item) { throw "item $Text not found" }
        $item.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
        try { $element.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern).Collapse() } catch { }
        "selected $Text in $Id"
    }
    'gettext' {
        $element = Find $Id
        try { $element.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value } catch { $element.Current.Name }
    }
    'listwindows' {
        $condition = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ProcessIdProperty, $ProcessId)
        foreach ($w in [System.Windows.Automation.AutomationElement]::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children, $condition)) { "{0} | {1}" -f $w.Current.AutomationId, $w.Current.Name }
    }
}
