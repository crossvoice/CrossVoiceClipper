# L2 · Web client foundation mockups (2026-12-08)

Slice L2 of the [roadmap](../../crossvoice-clipper/ROADMAP.md): the React and TypeScript web client served by the Host on 127.0.0.1
(D141, D145), for Linux and as a Windows option (D140), with the work going on when the browser leaves (D144). After the
[L2 audit](../../crossvoice-clipper/reports/L2-AUDIT-20261208.md). The web client copies the settled screens (first start 11 A and 22 B,
the Models page 21 A with 23 A, Projects 01 B and 12 B with their dialogs), so only what it adds is drawn here (D52, D53), in the
settled [visual system](../visual-system/VISUAL-SYSTEM.md).

**State:** drawn on 2026-12-08; I went with 121 A, 122 A (no second instance, with a notice) and
123 A, and settled the eleven behavior points as written (D147, D148).

## How to read the mockups

- Static PNGs at 1600 × 900 logical pixels, rendered at scale 1.5 (2400 × 1350).
- The browser around Clipper is a neutral frame, not any one browser. The web client has no caption bar of its own: the
  browser's tab shows «CrossVoice Clipper».
- The copy is Spanish, my language. L2 adds its keys to both catalogs (D10).
- **The data is illustrative:** folders, sizes, the port and the projects are invented.
- Numbering leaves 111–119 to S11. New components are in [l2.css](l2.css); `build.py` writes the HTML and `render.ps1` the PNGs. The
  shared sheets apply to every alternative.

## Screens

| # | Screen | A | B | C | Shared | Choice |
| --- | --- | --- | --- | --- | --- | --- |
| 121 | The folder browser served by the Host | [A window with places](png/121-explorador-A-lugares.png) | [An editable path and one list](png/121-explorador-B-ruta.png) | [Columns](png/121-explorador-C-columnas.png) | — | **A** |
| 122 | Already open in the other client (Windows) | [Tell](png/122-abierto-A-avisar.png) | [Tell and switch](png/122-abierto-B-cambiar.png) | [Go to the open one](png/122-abierto-C-ir-al-abierto.png) | — | **A** |
| 123 | Reconnecting · Clipper closed | [Banner](png/123-reconexion-A1-aviso.png) · [closed](png/123-reconexion-A2-cerrado.png) | [Loading screen](png/123-reconexion-B1-pantalla.png) · [closed](png/123-reconexion-B2-cerrado.png) | [Footer](png/123-reconexion-C1-pie.png) · [closed](png/123-reconexion-C2-cerrado.png) | — | **A** |
| 124 | The folder browser: what can happen | — | — | — | [Shared](png/124-explorador-hoja-estados.png) | — |
| 125 | The browser version: what can happen | — | — | — | [Shared](png/125-navegador-hoja-estados.png) | — |

## Alternatives

### 121 The folder browser served by the Host

A browser gives no paths of the PC, so the Host lists the folders and the web client shows them (the audit's §5.3 option a). In
L2 it chooses the library folder (first start, changing it in Projects) and a model file to import (`.gguf`); in L3 it also
serves sources and the export folder.

- **A · A window with places.** As the system's own dialogs: places and drives on the left, the path as clickable parts on top,
  the folders with their date and contents, «Nueva carpeta», and the chosen path with its facts at the bottom. The most familiar.
- **B · An editable path and one list.** A path field to type or paste into, places as chips, one list of folders and «Nueva
  carpeta aquí» at its end. The smallest; quick for someone who pastes paths.
- **C · Columns.** Each folder opens in a new column to the right, with the chosen one's facts in the last column. The whole path
  stays in sight, but it needs a wide window.

### 122 Already open in the other client (Windows only)

One Clipper per data folder (Technical Architecture §7): either the desktop app or the browser version. On Linux there is only the
browser version.

- **A · Tell.** A Clipper dialog says where it is open, with a button to go there («Ir a la app de escritorio», «Abrir en el
  navegador») and «Cerrar». To switch, the user closes the open one first.
- **B · Tell and switch.** The same, plus «Cerrar … y abrir aquí», which closes the other one and opens this one. If the other one
  is working (a download, an extraction, an export, a library move), a second question says what will pause.
- **C · Go to the open one.** No dialog: the desktop window comes to the front, or a browser tab opens on the open one, with a
  short notice inside it that Clipper was already open there.

### 123 Reconnecting and a closed Clipper (web only)

The tab lost its connection (the PC slept, the browser froze the tab) or Clipper closed (by itself, D144, or with the PC).

- **A · Banner.** A blue banner on top says it is reconnecting; the page stays visible but takes no clicks. Closed: the page is
  replaced by «CrossVoice Clipper se ha cerrado» with how to open it again.
- **B · Loading screen.** The loading screen (18 B) covers the page while reconnecting, and says «se ha cerrado» on the same screen.
- **C · Footer.** The footer turns amber with «Sin conexión · reconectando» and the buttons are disabled. Closed: a dialog.

## Proposed behavior (applies to the chosen alternatives)

1. **Launcher.** On Windows a shortcut «CrossVoice Clipper en el navegador» (the desktop app's program with a switch: in L2 inside the
   candidate's folder, in S11 from the installer). On Linux, a script in L2 (the menu entry is S11, D143). It starts Clipper if needed
   and opens the default browser. On Windows the desktop's loading screen (18 B) shows while Clipper starts.
2. **One Clipper per data folder.** Either the desktop app or the browser version, told as the chosen 122. Opening the browser version
   again opens another tab of the same Clipper (125 case 1).
3. **The launch address** carries a code that works once, for 60 s. Then the tab keeps working and can be reloaded; the address copied
   to another browser gives no access (125 case 4). It replaces L1's key in the address.
4. **Tabs.** Several tabs work at once, and every change shows in all of them at once.
5. **Closing the tab stops nothing** (D144). Clipper closes by itself when no tab has been open and nothing has been running for 5
   minutes (a model download, an extraction, an export, a library move, a link download), which frees the graphics card's memory (125
   case 3).
6. **Reconnecting** (123). When the connection drops and Clipper still answers, the page reconnects by itself and reloads what it
   shows; meanwhile it takes no clicks. If Clipper does not answer within 10 s, the page says it closed.
7. **The folder browser** (121, 124) shows the personal folders, the drives (Windows) or the mounted devices (Linux), never hidden
   folders; it creates folders and takes a typed or pasted path. The checks (free space, writable, a folder that does not exist) are
   the desktop's.
8. **«Abrir en el Explorador»** opens the folder in the system's file manager, on the same PC (125 case 5). On Linux it reads «Abrir en
   el gestor de archivos».
9. **What the web client has in L2:** Projects (the list, creating with a template, renaming, deleting, the library and changing it)
   and Models (the first start's download, the graphics card, the models, importing, activating, removing, loading and releasing the
   language model). Categories, Exportación, Ajustes, Incidencias, the version notice and opening a project come with their L3 slice;
   until then they are not shown, so no page is empty.
10. **Language.** The saved one. At first start it starts from the browser's language («Tomado del navegador»), as the desktop starts
    from Windows'; a change applies to every open tab.
11. **Errors** in an action show as in the desktop, with their message. «Ver diagnóstico» and the diagnostics window come with
    Incidencias in L3.7; until then nothing links to them, and every event is still kept in the diagnostics folder.
