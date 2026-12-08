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

Slice S4 adds `--s4`: the Voices tab (51 A, a character with its strictness, the 51 sheet states),
the single-voice question (52 A), preparation in the Sources tab (53 A), the graphics card list on
the Models page (54 B) and the Settings strictness, in Spanish and English. It needs no model, tool
or network:

- the Host gets fake media, language detection, links, preparation and GPU probe. They implement
  the Engine's internal interfaces through `DispatchProxy` (`VoicesRender.cs`), so the Engine grants
  this tool no access; preparation answers from scripted lines with a fake voice fingerprint per
  voice, as the tests' fake does;
- a file can fail (`Fail`) or hold at a share of its transcription (`Hold`), which gives the
  «No se pudo preparar», «Transcribiendo 38 %», audio engine restarted and preparing states;
- downloads never leave the process: the Models page shows the download waiting;
- after the shots it drives the view models through a chip, a taken name at «+ Otro personaje»,
  a strictness step and «Usar la de Ajustes», «Sí, todo es de…» and a graphics card choice, and
  checks what the Engine stored;
- WPF binding errors are collected with the missing catalog keys; any problem makes the run exit 1.

```powershell
tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe .local\evidence\s4-20261119\screens --s4
```

Slice S5 adds `--s5`: the Extraction tab (61 A: before «Extraer», no character recognized, no
compatible graphics card, running, paused with a failed source, finished), the cancel question, the
Library (62 A: empty, a speech clip and a special sound chosen, the pending, «Sin categoría» and
sounds filters) and the Models page's noise reduction row, in Spanish and English. Extraction is not
run: the Host has the S4 fakes, and the Extraction tab and the Library are given the S5 mockups'
illustrative data in the Host's contracts (`ExtractionRender.cs`), with a synthetic signal as a clip's
audio, so nothing is heard and no model is needed. It checks the banner's buttons per state, a row's
stages, «extraction.progress» moving a row, the waveform and the filters.

```powershell
tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe .local\evidence\s5-20261119\desktop --s5
```

Slice S7 adds `--s7`: the Library with the clip editor (71 A: a pending clip; 72: context, dragged edges,
two cut marks, a failed save, a join; 73: a sound nobody holds, a reviewed clip, «Rechazados», the search
and «Buscar en todos», the reclassification notice) and the dialogs of 74 (reclassifying, extracting the
whole Library again), in Spanish and English, with S5's data and S7's fields (`EditingRender.cs`). It
checks the main action per state, the draft, the fragments and their hint, the join and the search.

```powershell
tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe .local\evidence\s7-20261119\render --s7
```

Slice S8 adds `--s8`: the project's «Exportación» tab (81 B: a `.cvo` with its Overlay page, a folder exported again,
running, done, failed, a character without clips), the export profiles page (82 B) with its dialog (editing and
duplicating) and the export folder in Ajustes, in Spanish and English (`ExportRender.cs`). The profiles and the folder
are the Host's; the tab gets the S8 mockups' illustrative data through `ExportViewModel.Apply`. Nothing is exported.

```powershell
tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe .local\evidence\s8-20261120\desktop --s8
```

Candidate s8.1 adds `--s8.1`: the Models page (21 A) with an imported model split into two files that lacks one of them
in the store, as a split model imported before s8.1 is: «Faltan archivos» on its card, «Quitar» only while it is not
active and no download bar, in Spanish and English (`ModelsRender.cs`). The models are tiny fake GGUF files imported
through the Host; nothing is loaded. It also renders the Extraction tab paused because the language model did not
load (each reason, in red, with «Reanudar») and checks the reason-specific help of a load failure.

```powershell
tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe .local\evidence\s8.1-20261206\render --s8.1
```

Candidate s8.3 adds checks to `--s5`'s finished states: «Reintentar las N fuentes» shows in the project banner only when a
finished extraction has failed files, with the right count, and its command reaches the Host.

`--player` (D89) renders nothing: on the WPF dispatcher it drives the Desktop's `PcmPlayer` and
`PhrasePlayer` with silent pieces, so nothing is heard, and checks the pieces they ask for, the
position while playing, Stop, the end of a file, a failed piece, quick toggles and a sample from its
start to its end. It needs a sound output device and says nothing about what is heard; the exactness
of the pieces is checked by the tests and by `--live-audio` in the test project.

```powershell
tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe unused --player
```

```powershell
dotnet build tools\ui-render\UiRender.csproj -c Debug
```

```powershell
tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe .local\evidence\s2-20261118\screens
```

Slice S10 adds `--s10`: «Incidencias» with its count and the diagnostics window's «Enviar informe» (101 A), the report form
empty and filled with what will be sent (102 B), an invalid email, the service's limit, no connection and a report sent
(sheet 104), the sent reports and the privacy notice, and the version notice in the caption (103 A) read from a test
release file, in Spanish and English (`ReportsRender.cs`). Reports go to a small reporting service on 127.0.0.1 inside the
tool, answering with a receipt or a limit; the exact bytes it received are kept
as `report-sent-<language>.json`, checked for the transcript and the names it must not hold, and can be run through the
service's own rules. The Desktop's preferences go to the run's own data folder.

```powershell
tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe .local\evidence\s10-ui-render --s10
```
