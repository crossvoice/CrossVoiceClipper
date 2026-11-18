# UI checks

[`Invoke-ClipperUi.ps1`](Invoke-ClipperUi.ps1) drives a running Clipper candidate for
visible checks: it reads the user's idle time and the monitors, captures windows to PNG
and acts on controls by their `AutomationProperties.AutomationId`.

These checks open windows on my own desktop. Before a run:

- check `-Action idle`; if I am using the PC, stop and keep to builds, headless
  tests and documents;
- start the candidate with `CROSSVOICE_CLIPPER_DATA` pointing to a throwaway folder, and
  give it a throwaway library folder, so my data is never touched;
- never close my windows.

| Action | Use |
| --- | --- |
| `idle` | Seconds since the last input, the foreground window and the monitors |
| `capture -Out file.png` | The window's own content (`PrintWindow`) |
| `screen -WindowName ClipperMainWindow -Out file.png` | What the screen shows over the main window: dialogs, menus and the darkened window |
| `click -Id <AutomationId>` | Invoke a button |
| `settext -Id <AutomationId> -Text <value>` | Set a text box |
| `combo -Id <AutomationId> -Text <item>` | Choose a combo box item by its text |
| `gettext -Id <AutomationId>` | Read a value |
| `listwindows` | The process's top-level windows |

A button that opens a modal dialog blocks the call until the dialog closes: start that
`click` in a separate process, then act on the dialog.

```powershell
$env:CROSSVOICE_CLIPPER_DATA = "$env:TEMP\clipper-check\data"
```

```powershell
$p = Start-Process artifacts\candidates\s0\CrossVoiceClipper.Desktop.exe -PassThru
```

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\ui-check\Invoke-ClipperUi.ps1 -Action capture -ProcessId $p.Id -Out shot.png
```
