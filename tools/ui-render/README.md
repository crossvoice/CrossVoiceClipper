# Off-screen renders

`UiRender` renders the Desktop's real screens to PNG without opening a window, so screens can
be checked while I am using the PC (see [ui-check](../ui-check/README.md) for driving a
visible candidate).

How it works:

- A Host runs in this process, on the pipe of a `HostConnection`, with a throwaway data folder
  and library under the system temp folder, deleted at the end.
- It seeds the S2 mockups' situation through the real API: the «Tarkov PMC» template copied
  from Squire Boy, published at version 2 with a version 3 draft, and four projects.
- It drives the real view models (navigation, selection, commands) and lays out the main
  window's content and the dialogs in never-shown `HwndSource`s, at 1600 × 900 logical pixels.
  The PNGs are rendered at scale 1.5.
- Every shot is written in Spanish and English. A text that shows a catalog key («[Key]») is
  listed in `problems.txt`. The run ends by applying the template update through the page's
  command.

Limits: tooltips, popups and the darkened window behind a dialog are not drawn, and dialogs are
drawn without their window frame.

```powershell
dotnet build tools\ui-render\UiRender.csproj -c Debug
```

```powershell
tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe .local\evidence\s2-20261118\screens
```
