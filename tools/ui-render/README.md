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
- Every shot is written in Spanish and English, and since I1 in German too, the pilot with the
  longest words. A text that shows a catalog key («[Key]») is listed in `problems.txt`; a one-line
  text wider than the place it got is listed in `cut.txt` (some are cut on purpose, such as long
  file names). The run ends by applying the template update through the page's command.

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

`--voices-named` draws a character looked for where the others say the name (D307, sheets 261 A and 262), with the same fakes: its page
at 1600 × 900 and at 1080 × 1840, the names being changed, the search off by hand, a name nobody says, and the search off by itself
at the third reference. Any language, with `--languages`. It checks what the row says in each state and that the switch, the names and
the answers reach the project.

```powershell
tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe .local\evidence\voces-named-20261224\desktop --voices-named
```

`--voices-enough` draws when to stop confirming (D314 and D315, sheets 264 A, 264 C and 265), with the same fakes and answers given through the
Engine: a character not recognized yet, one with few references, one still learning, one that needs no more, a single character, and all
of them ready, at 1600 × 900, in a small window and in a vertical one. Any language, with `--languages`. It checks the box's title, text
and button, each character's steps and state, and the foot of the list.

```powershell
tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe .local\evidence\voces-enough-20261228\desktop --voices-enough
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
checks the main action per state, the draft, the fragments and their hint, the join and the search, and the
playhead: where «Escuchar» starts after a click and after a play, that a cleaned clip's context is asked for
cleaned, once, and that a press on an edge or a cut mark let go without a 4 px drag puts the playhead on it
(Technical Architecture §13).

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

Slice M1 adds `--m1`: Qwen4 35B A3B as the recommended model (D244–D247) with the real catalog, on a fake RTX 3070 with 8 GB
where it does not fit whole, in Spanish and English (`M1Render.cs`): 172 A (its card in Models, slower on this card) and 173 A (the
first start, with «Descargar Qwen 3.5 4B en su lugar», which it then uses) with 31 GiB of system memory; 174 B (the first start and
Models, then Qwen4 chosen anyway and back) with 16 GiB; 175 A (the notice after an update with the 4B active, then the Models page while
Qwen4 downloads to become active). Each PC has its own Host and data folder; the downloads are zeros that move slowly and never leave
this process, and nothing is loaded. It checks what the view models show. 202 A (D259) comes with the 31 GiB PC: «Memoria extra» in the
active model strip at 1 GB, then 8 GB and back, each read again from the Host.

```powershell
tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe .local\evidence\m1-ui-20261217\desktop --m1
```

Slice M2 adds `--m2` (`M2Render.cs`, D249), in Spanish and English: «Añadir fuente» with a folder of 1.204 files (176 D), the clips folder of
another project and the library's own folder (177 A), and a folder that may be added, its count above the track step; Proyectos with «⋯»
on each row, its menu laid out on its own and the bin of the hovered row (179 A with B; the pointer cannot hover off screen, so the bin is
shown by hand for the picture); Fuentes with a folder of 640 fake files, folded and unfolded, and the banner preparing, paused (on Fuentes
and on Voces) and resumed (178 B). One file holds at 35 % of its transcription, so the work stays «Preparando». It checks that a folder of
more than 200 files opens folded without file rows, that its unfolded list lays out only the rows in sight, that a click on «⋯» does not
open the project, and the Library with 70.000 synthetic clips: its table lays out only the rows in sight, a read since a revision is merged
in place (new real clips first, new composed ones last, gone ones out, the chosen clip kept), and a filter change is one Reset.

```powershell
tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe .local\m2-ui\desktop --m2
```

Slice M3 adds `--m3` (`M3Render.cs`, D251), in Spanish and English: «Igualar el volumen de los clips» in Ajustes, on by default (180 A1),
the project's choice in «Ajustes del proyecto» (180 A2) and the Library's chip «Volumen igualado · +21 dB» for a levelled clip (180 A3),
gone for a clip that is not levelled.

```powershell
tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe .local\vol1\ui-m3 --m3
```

Slice M4 adds `--m4` (`M4Render.cs`, D254), in Spanish and English: the grid of published clips by category under the Library's editor and
the decision moved up (182 B) at 2560 × 1400, 1920 × 1040 and 1600 × 900, where the whole decision must show without scrolling; a
project's cover (183 A): the pencil on the banner, «Editar portada» empty, with a file that is not an image, framing, whole and with the
current cover, the banner and Proyectos; and the cover in Exportación (184 A). The covers go through the real Host. It also checks how
the Desktop reads an image (a photo's eight orientations, what is refused), frames it and writes it. `--es` or `--en` renders one
language, so both can run at the same time into one folder.

```powershell
tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe .local\m4\ui --m4
```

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

Slice S10 adds `--s10`: «Incidencias» with its count and the diagnostics window's «Informar en GitHub» (101 A), the text it
copies (121 B, S11.4b), checked for the transcript and the names it must not hold and kept as `issue-text-<language>.md`, and the
version notice in the caption (103 A) read from a test release file, in Spanish and English (`ReportsRender.cs`). The Desktop's
preferences go to the run's own data folder.

```powershell
tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe .local\evidence\s10-ui-render --s10
```

Slice M5 adds `--m5` (`M5Render.cs`, D253), in Spanish and English: «Duplicar…» as it opens, with the clips, without the settings, without the
sources and without room (185 A), the copy being made on a drive that cannot share the audio and its end (186 A), with the mockups' numbers. It
checks how the parts follow each other, both menus, the name proposed and the next one, and makes one copy through the real Host:

```
tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe .local\m5\ui --m5
```

Slice M8 adds `--m8` (`M8Render.cs`, D255, D256, D261), in Spanish and English: the assistant's tab and panel over M4's Library, its width and the
narrow window, a plan before and while it runs, the permission, the waits, no model, the clips of a card and what single actions leave. The
conversations are the sheets', in the Host's contracts. Then it uses the panel against the real Host with a fake model: a card pressed and undone,
the Library filtered, a page and a project opened, a question cancelled, «+». M7.1 adds the guide's sections while the model loads and without one (199), an answer being written, finished, stopped and
with something left out (206), and a section unfolded, read from the real Host (205 B). It writes the panel's width in the Desktop's preferences, so it needs a
data folder of its own. It takes `--es` or `--en`:

```powershell
$env:CROSSVOICE_CLIPPER_DATA = ".local\m8\render-data"; tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe .local\m8\ui --m8
```

Slice M9 adds `--m9` (`M9Render.cs`, D300 to D304), in Spanish and English: the answers about Clipper with its files and about a series with each fact's page, the limit reached in both places, the cards of the new
actions (duplicating a project, a category's texts in their boxes, an export profile, the Library's folder, the Compositor's lines, deleting rejected clips and files with their voice samples), and the Library with «Borrar» beside «Recuperar» and
the bar of the «Rechazados» filter. Run `UiRender.dll`, with a data folder of its own:

```powershell
$env:CROSSVOICE_CLIPPER_DATA = ".local\m9\render-data"; dotnet tools\ui-render\bin\Debug\net10.0-windows\UiRender.dll .local\m9\ui --m9
```

The vertical-window audit adds `--narrow` (`NarrowRender.cs`), in Spanish and English: every main page and project tab (S4's sources and voices,
S5's extraction running, M4's Library) and the assistant open over the Library, laid out from 1600 down to 500 in steps of 10. For each page it
writes in `narrow.md` the narrowest window in which nothing more is cut than at 1600 (an element laid out narrower than it needs, which WPF clips),
what is cut first, and what is cut or ends in «…» at 1180 and 870; it shoots each page at 1600 × 900, 1180 × 1900 and 870 × 1900. It changes
nothing in the Desktop. It takes `--es` or `--en`:

```powershell
tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe .local\evidence\vertical-20261222\desktop --narrow
```

V1 of the vertical window (Technical Architecture §43) checks the shell first, at 1600 × 900, 1280 × 900, 1080 × 2512, 800 × 900 and 720 × 600:
the sidebar's step, each name in its tooltip, the footer's tip only from 1000, nothing cut in the sidebar, the project's header or its tabs, every
tab shown or in «Más» (which says the chosen tab's name when it holds it), and the assistant beside Voces but over the Library at 1600. Its
problems make the run fail. `--shell` runs only those checks, without the page-by-page measure:

```powershell
tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe .local\evidence\vertical-20261222\v1-desktop --narrow --shell
```

V2 adds the pages with two panels at the same sizes: the Library side by side, one above the other or one at a time (a clip opened in the
whole page, «Siguiente», «Volver a la lista»), its filters in two rows and a narrow table; Voces with the characters above; Exportación in one
column with what will be generated and the buttons under the choices and the Overlay page's cells at their own height; «Colocación»'s
choices and order on each; and, at 600 high, the project's page that scrolls as a whole while the Library's list and Voces' samples keep
their room. It uses a throwaway data folder when `CROSSVOICE_CLIPPER_DATA` is not set.

V3 adds every other page, project tab and state (Categorías, Proyectos, Modelos, the export profiles, Ajustes, Resumen, Fuentes with and
without a file open, a character in Voces, Extracción before it starts and running, «Cobertura», the Compositor, the project's settings and
the first start) at 1080 × 2512, 1280 × 900, 800 × 900 and 720 × 600, each failing on any cut that is not already there at 1600, and the
licences drawn at a monitor turned upright's width less the dialogs' margin, with their two lists one above the other.

`--template-copy` confirms the dialog that copies a template before its list of templates arrives (`TemplateCopyRender.cs`): «Duplicar» must
make the whole copy, and «Nueva plantilla» must wait for the list unless it starts empty. It draws nothing and reads the result from the Host.

```powershell
tools\ui-render\bin\Debug\net10.0-windows\UiRender.exe .local\evidence\template-copy --template-copy
```
