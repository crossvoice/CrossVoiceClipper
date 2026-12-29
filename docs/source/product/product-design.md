---
title: "CrossVoice Clipper — Product Design"
version: "0.53"
status: "Settled on 2026-11-18 (D54); updated with D57, D58, D61, D62, D64, D69–D74, D82, D83, D85, D86, D90–D94, D98, D99, D101, D102, D104, D106, D108–D114, D133–D136, D140, D143–D145, D197, D199, D212, D213, D244, D246, D249, D251, D253, D254, D259, D262, D265, D266, D267, D270, D271, D272, D273, D274, D276, D277, D280, D281, D282, D283, D286, D287, D292–D299, D314–D318, D322"
date: "2026-11-18"
---

# CrossVoice Clipper — Product Design

Living specification: it is edited to reflect the current intent. My decisions are
recorded in [DECISIONS](../../crossvoice-clipper/DECISIONS.md) and cited here as
D1, D2, and so on. Content not tied to a specific decision comes from the
[prototype assessment](../../origin/PROTOTYPE-ASSESSMENT-20261118.md) and was settled
with this version (D54).

## 1. Purpose

Turn audio or video (local files, folders or links) into a library of short voice clips:

- speech phrases, transcribed;
- special non-speech sounds, such as laughter, screams or crying.

Each clip is attributed to its character and classified by category, ready for a
soundboard.

CrossVoice Overlay is the problem and Clipper is a solution: not the only one, since
the Overlay community may produce audio however it likes. Clipper can also serve other
third-party applications (D4).

Clipper is a Windows desktop application, and it also runs on Windows and Linux (Ubuntu LTS) as a web client served
on the same PC, which the user opens in the browser (D140, D143). Work goes on when the browser leaves (D144). Using it
from a phone or another PC is decided later (D145). macOS is out of scope.

## 2. Users

- Creators of soundboard Profiles for games: character voices, streamers or voice packs.
- Players who want lines from a specific character without cutting them by hand.
- Users of other applications who need organized short clips.

## 3. Principles

These come from contracts the prototype proved in real use, and are kept in the new
project:

1. **Local:** audio, transcripts and voice profiles never leave the PC. The network is
   only used for:
   - downloading sources and models;
   - reading the latest release of Clipper's GitHub repository once per start (D41, D136);
   - wiki pages and searches for an assistant's template or a question about lines, with the permission I choose for them: first wikis, then,
     each time I allow it, Steam's guides and other pages, with no key or charge; never a site whose rules refuse a program, and only
     the search's words, the pages' names and addresses go out (D272–D274, D283).

   Clipper sends no error report: the user posts one on GitHub (D197).
2. **Explicit human confirmation:** no automatic assignment becomes a voice reference
   or a truth. Suggestions stay suggestions.
3. **Non-destructive edits:** backup, Undo, autosave of valid edits and Retry on failure.
4. **Clips with provenance:** every clip keeps a 48 kHz mono WAV master in the library
   (D20), from which exports are produced (D17). It also keeps its catalog data:
   - source and source time;
   - character and category;
   - the model that classified it (D22);
   - who approved it: a person or the system.

   Clips respect a global maximum duration, 10 s by default (D19).

## 4. First-version scope (D3)

- **Sources (D25):** local video or audio files, folders, and individual YouTube or
  Twitch links downloaded locally. Playlists, live streams and DRM content are excluded.
  A folder holds at most 1,000 audio and video files, more than a whole series of episodes, and a folder of Clipper's own
  library (its root, or any project's folder, such as another project's clips) is never a source (D249: 176 D, 177 A).
- **Repeated sources (slice M7.4, D270, D271):** a file whose audio is the very same as another's is not added twice (D80), but the
  same episode under another name, in another quality, cut, or inside another video comes in as new. Once prepared, Clipper compares
  what is said in the files and Fuentes marks the ones that are the same as another or inside another, with how much, and «Sobra» on
  the copy it would leave out: the one with fewer published clips, then the one that says less. «Repetidos» shows each file that stays
  with its copies under it (D299). «Excluir del proyecto» leaves it out,
  for a file of its own too, and can be undone; its clips stay. Recaps and clip shows, which share only parts, are never left over. A
  file not transcribed yet is not compared, and another dubbing is never found, since it says other words.
- **Multi-voice sources:** several characters in the same source, identified from
  references the user confirms.
- **Publication (D24):** clips that pass every control are published automatically;
  doubtful clips wait for review. A special sound publishes by itself only when its source was
  answered as one voice and it is laughter or a scream; whose a wordless sound is cannot be told by
  its voice, so the others wait with the character their context suggests (D102).
- **Special categories (D35):** speech phrases, plus four groups of non-speech vocal
  sounds:
  - laughter;
  - screams;
  - crying and whimpering;
  - sighs and effort sounds.
- **Review (D37, D106, D108–D113):** a full clip-by-clip editor, as in the prototype, inside the Library.
- **Models (D38, D44, D244):** a guided download on first start. The language model comes
  from a list of recommended models I have tried; the audio models are fixed
  by each Clipper version. Since M1 the recommended one is Qwen4-35B-A3B (27.5 GB with its image reader, D295), with Qwen 3.5 4B
  as a lighter option, suggested to a PC with less than 32 GB of system memory (D246). «Memoria extra» sets how much
  system memory the language model may use to avoid reading the same instructions again, 2 GB unless changed (D259, D266).
- **Export (D8, D17, D20):** global export profiles that produce either:
  - a CrossVoice Overlay Profile (`.cvo`) ready to import, with its audio in Opus,
    Overlay's default format;
  - audio files in any format (WAV, FLAC, Opus and others) with a catalog, for
    third-party applications.

  A WAV export dragged into Overlay is converted by Overlay itself.

  Details of each export:

  - **`.cvo` (D23, D27, D46, D116, D121):**
    - the user chooses one character; every category switched on in the project becomes a Voiceline
      (Overlay's command) whose clips are its variants, all on one page; a category without clips of that
      character stays as an empty Voiceline to fill in Overlay, and clips longer than 10 s go in too, for
      Overlay to ask for a trim;
    - the Profile contains only that page and its Voicelines, in the Classic style, so Overlay never opens it
      in a style the page cannot use;
    - a project with a cover puts it in the Profile, the same for all its characters (D254);
    - shortcuts, appearance and other Profile data are completed in Overlay after import;
    - Overlay decides how variants play.
  - **Audio folders:** files use the fixed naming pattern `Character_categoryN_text.ext`
    (D26), with the words of a name joined and without accents (`SenorNu_FollowMe3_follow_me.wav`, D119). The
    catalog is written as JSON and CSV (D30). Each entry carries file,
    character, category, text, translation, source, start and end in the source,
    duration, approval, classifying model, date and SHA-256 (D48).
  - **Where and how often (D117, D118):** exports go to one export folder set in the settings, with a folder per
    project and profile. Exporting again leaves the folder equal to the Library: each clip keeps its name and
    number, new clips are added, and the files of clips no longer published go to the Recycle Bin; files Clipper
    did not write are never touched. Only published clips are exported.
  - **Built-in profiles (D29, D45):**
    - CrossVoice Overlay (`.cvo`) and Opus / OGG, both with Overlay's Opus parameters;
    - WAV 48 kHz and FLAC, both lossless and mono.
- **Translation (D32):** each clip's text is translated with the local model into the
  interface language. A failed translation never stops an extraction. With Qwen 3.5 4B, only into the languages it does well
  enough; in the others the clip keeps its text until a model that does it is the active one (D296).
- **Interface:** CrossVoice Overlay's 30 languages, Spanish and English written by hand and the others translated by a
  language model, which Clipper says (D10, D286, D287).
- **Data:** starts from scratch; nothing is migrated from the prototype (D6).
- **Hardware (D61, D62, D64):** processing on the GPU only. Without a compatible GPU,
  Clipper says so instead of running on the processor.
  - The first version supports NVIDIA GeForce RTX 3070 or newer only.
  - Since M1 the recommended language model needs 32 GB of system memory; on a card it does not fit whole,
    part of it stays in system memory and extraction is slower, about 4 times on an 8 GB card (D244, D246).
  - AMD comes in a later version, and Intel GPUs are out of scope.
  - Only an RTX 5090 has been tested so far.
- **Distribution (D34, D133):** an independent application with its own installer, offered on its
  own section of the CrossVoice website and as releases of a public GitHub repository that holds its
  source code; not on Steam. Overlay can link to it. The first versions are local candidates (D7).
- **Updates (D41, D136):** once per start Clipper reads the latest GitHub release; when it is newer,
  the caption shows a notice next to the version with «Descargar», which opens the release's page.
  Clipper never downloads or installs anything by itself.
- **Error reports (D33, D138, D197, D199):** «Incidencias» at the bottom of the sidebar opens the
  diagnostics window, as in Overlay; its «Informar en GitHub» shows the text it will copy, in English:
  the versions of Clipper and the OS, the graphics card and the errors and warnings of the last 7
  days, with the names and paths replaced and the tools' texts left out. «Copiar y abrir GitHub» puts
  it on the clipboard and opens a new issue in Clipper's repository, where the user pastes it and
  writes what happened. Issues are public, and Clipper itself sends nothing.
- **Phrase composer (slice N2 after the first version, D212, D213, D317, D320):** after a project's files are extracted, Clipper can compose new lines for each character and
  active category, up to 100 each, and leave them pending in the Library. Each joins two to four parts the character said in one same scene that sound alike, a word said alone among them, with a pause between them or inside a word both have; it is a setting, off by default, that each project can change. The «Compositor» tab asks the local model for lines on any
  request, or takes a typed line, made of runs of words said between real pauses in any source and, when typed, of the lines joined inside a scene, which are in the character's inventory too (D319), and sends them to the Library pending and without a category. Composed lines are always marked
  («Compuesta» in the Library, `composed` in the catalog, `_compuesta` in the file name); they are new sentences made of real audio, so
  a notice, shown once when the setting is turned on, says what they are and not to present them as real. Video from a composition is
  slice N3.
- **The assistant (slices M8, M7.1, M6.1 and M7.4, D255, D256, D261, D262, D265, D267, D270, D271):** a panel on the right of every page, in both clients, that opens with its tab or Ctrl + J and takes the
  width I give it. It explains how Clipper is used, answers about my projects with Clipper's own figures and does what I ask of it in Clipper, in any of
  Clipper's languages, with the same local model as the extraction: nothing leaves the PC.
  - It answers in the language I write in, whatever the interface's (Qwen 3.5 4B only in Spanish and English, and it says so; D296), and talks as in a chat: in its own words, following the whole conversation until I start another one or close Clipper, also from one project to another (D297), with the text appearing while it writes. It
    keeps to Clipper; for anything else it says that it is not its subject.
  - What it says about using Clipper comes from the user's guide, which is inside the program, and each answer links the sections it used, to read them right there. What the guide does not
    explain, it says that it does not know.
  - Clipper checks each sentence before showing it. One with a figure nobody counted, a button that does not exist or something it says that it has done is left out.
  - With the recommended model and 32,768 tokens or more, it looks at my projects by itself before it answers (M7.3, D276, D277): it reads every table of the
    project and of Clipper with queries that only read, what is said in a file, Clipper's comparison of the files and the guide, up to 30 looks, each one listed in the panel as it goes,
    with «Parar». It checks its answer against what it looked at and can only take words out of it; Clipper's check of each sentence does not run on these answers. It goes into the
    candidate as a trial, below its bars, which I judge by hand, and comes out before any public release if it does not convince me.
  - I can paste, drop or choose up to 10 images with a question (4 when the model is shared with system memory), and ask about them: a screen of Clipper, a notice, something of my
    projects (D292, D294). Only the recommended model reads them, with its image reader, which comes with it and loads only once an image comes (D295); it sees each
    whole and zooms in on a part to read what is small, and searches the guide (D293). The images stay in Clipper's memory and go only to the model on this PC; an order
    with images always asks. It goes into the candidate as a trial, below its bars.
  - Without a language model, the panel still searches the guide.
  - Among what it does, it removes files from a project, or excludes them, by name or by a rule such as the ones that start with a tag; the card says of each one whether another copy of it stays (D298).
  - Several actions are one plan, with a mark for each. What can be taken back has «Deshacer»; clips are listed to be heard on the card.
  - Its permission is «Desactivado», «Preguntar cada vez» (the default) or «Revisión automática», which does by itself only what can be taken back,
    and asks first in the nine languages where it did worse than in Spanish at doing only what was asked (D296).
    What deletes always asks, on a card of its own that says what is lost.
  - Which models may act was measured: the recommended one may, Qwen 3.5 4B only answers, in few words and with the guide's sections, and another imported model always asks.
  - It makes a template from a list I paste, such as a game's callouts: up to 40 categories, with the texts of Clipper's suggestions where one covers it and written by the model
    where none does. It is a draft in the conversation, which I correct row by row or in words; it survives closing Clipper, and no project can use it until I press «Crear plantilla».
  - Asked which sources are repeated, it tells Clipper's comparison, never its own guess, with a card of the files left over, each with its mark, which waits for my
    press; told to exclude them, it shows the same card with the permission I chose.
  - It makes a template from a wiki too (D272–D274): the model searches Wikipedia and the wikis of wiki.gg by itself, reads the whole page with the lines and drafts the template from
    the situations it read. The internet has its own permission: «Desactivado», «Preguntar cada vez» (the default, one question for each template) or «Revisión automática» for one
    template. Clipper's rules hold every request (only those wikis, at most 30 requests, nothing of my projects). A wiki that does not let a program read it, no page with the lines or the
    internet off offers «Pegar el texto»; it never makes the categories up. When the lines are on a site Clipper does not read, as Fandom, it says where and opens it for me
    (D283).
  - Beyond Clipper's wikis (D283), level by level and each time with my permission: any wiki whose rules let a program read it (Wikidata says which are a game's), then
    Steam's guides and other pages, with no key or charge; when nothing has them, «Buscar en el navegador» opens my browser with the search written. The requests for a search are mine to set (30 or more, or none), and it asks before going on. A question about what the wikis have
    gets an answer with its pages and the offer of a template.
- **Visual identity (D39, D52, D53):** CrossVoice Overlay's visual language (colors,
  typography, components and copy style), with a blue accent instead of Overlay's pink.
  - Color themes follow Overlay's.
  - The reference is Overlay's latest published version.
  - Every screen is first drawn as PNG mockups with alternatives, and one is kept
    before it is built.

## 5. Journey

1. **Sources:** add a file, folder or link (D25). Preparation (audio, transcription,
   voices) starts on its own in the background. «Pausar» in the project banner, on every tab, holds the sources' copying and
   preparation and the extraction together until «Reanudar» (D249: 178 B).
2. **Voices:** say who speaks. For a single-voice source one question inside the Voices tab is
   enough («is it all X?»), and it attributes the whole source without references (D85); with
   several voices, the user confirms samples per character. Confirmed voices recognize every
   source of the project (D86). Once a character is recognized, its own page keeps suggesting
   phrases to confirm or reject, doubtful ones first, and learns from every answer; no source asks
   because of speech nobody recognizes (D90). Its strictness adjusts itself from those answers, and a
   bar with how far the character is from having enough stays in sight while answering, and never goes
   down for answering (D91, D315). Beside it, and in the list of characters, Clipper says when a character
   needs no more answers and which one to go on with (D314). A phrase that is the
   character under heavy noise can be marked so: it stays the character's without teaching its voice
   (D92).
3. **Extraction:** each project has its own queue of sources, and only the open project
   is processed (D40). The user starts it with «Extraer» once the voices are ready; sources
   prepared later join it by themselves (D98). The queue shows each source's stages and
   supports pause and cancel, with no technical details in view. Noisy clips are cleaned when
   noise reduction is on (D99), and each clip's text is translated afterwards (D32).
4. **Review in the Library:** doubtful clips wait as pending in the Library (D24), and every
   clip is edited there, as in the prototype, with no separate review screen (D37, D106):
   listen with context, approve, reject, trim, split, join, re-categorize and undo.
   - Listening with context opens 5 s on each side, and 5 s more at a time up to 30 s; a clip can be
     lengthened into it within the duration limit (D112). A cleaned clip is heard cleaned with its context
     and its draft, as it will be saved (D281).
   - «Escuchar» starts where I click on the waveform, and the time after that at the trim's start
     (D280).
   - A rejected clip waits in «Rechazados», can be recovered, is never exported and never comes back
     with an extraction (D108). What the user approved, edited or rejected is never changed by an
     extraction or a reclassification (D112).
   - Every saved change can be undone, also after closing the Clipper (D112).
   - Pending clips classified with another model, or with an older text of their category, are
     reclassified only when the user asks (D22).
   - A whole Library can be extracted again; the confirmation offers, every time, keeping what the user
     reviewed or deleting everything (D109). Or it is only cut again: every clip keeps its text, category and
     decision, and only where it starts and ends changes (D322).
   - Corrections do not teach the Clipper yet; my review is measured to decide which rules
     change (D110).
   - A divider between the clips table and the editor drags both ways (D113).
   - Under the editor, a grid counts the published clips of each category, what a `.cvo` would hold, for the character filter; a click on
     a category filters the Library by it (D254).
   - A click on a column's header orders the clips by it, from A to Z, then from Z to A, then back to the newest first; each project keeps
     its order (D282).
5. **Library and export:** search and listen to clips; export with an export profile,
   either as an Overlay Profile or as audio files with their catalog.

## 6. Entities

Application-wide (shared by every project):

- **Model library and active model (D11, D38):** the models available on the PC, plus
  one active selection and its load settings for every project. On first start, a
  guided assistant downloads the needed models. It offers a maintained list of
  recommended models I have tried, which can change when better models appear.
- **Category catalog (D12):** categories managed in one place, inside their templates. Each
  category has a name, a definition of the intent sought, examples and what it does not include,
  and a type (D35): a spoken phrase, a special sound (laughter, screams, crying and whimpering,
  or sighs and effort) or either of them. A category belongs to one template (D70). Its name
  becomes the export name and the `.cvo` command, so it is never translated; the exclusions
  describe what does not belong without naming other categories. Classification uses the
  category's English texts, or an English translation the local model makes of the user's own
  text, never shown (D101, D104). A category of words can span several sentences, for quotes or
  long lines: consecutive sentences of the same character with short pauses are then classified
  together (D114).
- **Category template (D12, D70, D83):** a named set of categories, without versions. Every edit
  is saved at once and reaches the projects that use the template: a new category starts on in
  them, and a removed one goes, after a confirmation. A template's categories form one list,
  without groups (D74). Two ship with the application (D28, D71); they are edited like any
  template but not renamed or deleted (D72):
  - **Game communication:** the prototype's 15 categories plus `cry`, `scream` and `effort`;
  - **Squire Boy:** the commands of Overlay's Squire Boy Profile (its Personal, Tactical and
    Emote commands, plus Battlecry), with `Scream` and `Effort`.

  A later Clipper may bring a new version of a built-in template: it applies on its own if the
  user never edited that template; otherwise the user chooses «Usar la de Clipper» or
  «Mantener la mía» (D72).

  Their definitions, examples and exclusions exist in Spanish and English and were reviewed
  (D43, D70).
- **Category suggestions (D73):** a category without a definition, as a new one is, can start
  from one of the prototype's 50 suggestions, in six groups, with its texts in Spanish and
  English; a suggestion the template already has is not offered.
- **Clip duration limit (D19, D70):** the maximum clip duration, 10 s by default, from 2 to
  30 s. It is global only.
- **Audio defaults (D14, D70, D251):** background noise reduction, on by default; and «Igualar el volumen de los clips», on by
  default: every clip is heard in the Library and exported at one loudness (−20 LUFS, at most 24 dB up, never past −1 dBFS), while
  its master stays as it was cut. The Library's detail says by how much a clip is raised or lowered.
- **One tone for a character's clips (D316):** «Igualar el tono de los clips», off by default and one for every project: clips from
  different scenes are heard and exported with their tone brought closer to the character's usual one, a composed line piece by piece.
  It does not remove a room's echo, and the masters stay as they were cut.
- **Where a clip starts and ends (D322):** where the voice does, found in its sound, the same for the clips of one phrase and for composed lines. A clip that may hold a bit of something else
  at an edge is listened to once more on its own, and only a scrap or a word of the phrase beside it is taken off. When it is one of its own words that is cut short, the clip goes on until the word is whole.
- **The room's echo (D318):** «Quitar el eco de la sala en los clips», off by default and one for every project: with it on, a clip is cut without the echo of its room.
  It holds for what is cut from then on, and its model (118 MB) is downloaded when it is turned on.
- **Voice threshold default (D15, D70):** the starting recognition threshold for new voices: a
  minimum similarity of 0.65 and a margin of 0.10, chosen on a five-step strictness scale or as
  two custom values.
- **Library root (D16):** the folder that holds one subfolder per project. Changing it
  offers two options: move the projects to the new folder, or use the new folder as it
  is and leave the current projects where they are (D58).
- **Export profiles (D17, D26):** named export settings usable by any project. A
  profile sets the target (audio folder or `.cvo`) and the audio format. File naming is
  fixed. Four ship with the application (D29), read-only; more can be created, in WAV, FLAC, Opus, MP3, OGG Vorbis
  or AAC with their quality and sample rate, always mono (D121).
- **Export folder (D117):** one folder for every export, by default `Documentos\CrossVoice Clipper\Exportaciones`.

Per project:

- **Project:** one library, with its sources, characters and categories. Its categories
  come from the template it uses, chosen when the project was created (D12) and changeable
  later (D82). The project follows the template as it is now (D83).

  Its subfolder carries its name, so project names are unique (D58):
  - renaming also renames the subfolder, and changes nothing if Windows blocks it;
  - deleting moves the subfolder to the Windows Recycle Bin after a confirmation, with a
    warning first when the folder is too large for the Recycle Bin. A project deleted from inside is closed first, so its work
    stops and its files are free. Proyectos offers it on each row: a «⋯» menu (Abrir, Renombrar, Abrir carpeta en el Explorador,
    Eliminar proyecto…), the same menu on a right click, and a bin on the hovered row (D249: 179 A with B);
  - duplicating (D253) makes another project with the parts chosen: its sources with their audio and preparation, its settings, its
    confirmed voices, which go only with their sources, and, when marked, the Library's clips with their review. The original does not
    change, and exports are never copied.
- **Project template (D82, D83):** «Ajustes del proyecto» shows the template and «Cambiar
  plantilla», which shows the template cards and what the change does; after it, all the new
  template's categories are on. A project from before S2, or whose template was deleted, chooses
  one there; it keeps its sources and settings meanwhile.
- **Category switches (D36, D83):** a project can turn its template's categories on and off; at
  least one stays on. A category added to the template starts on, and a project left with none
  on gets all of them on.
  Categories are created and edited only in the global management.
- **Cover (D254):** a project shows its initials, or an image of the user's framed in a square, as Overlay's Profiles do; it is seen in
  Projects and in the project, and goes in its `.cvo` exports.
- **Audio override (D14, D251):** a project may follow the global noise reduction and «Igualar el volumen de los clips», or
  turn each on or off for itself.
- **Source:** a file, folder or link, with its provenance and its automatically
  detected language, which the user can correct (D18). No seasons by default; grouping
  sources is optional.
- **Voice (D13, D15, D86, D90, D91):** a character of this project with references confirmed by the
  user and a recognition threshold that adjusts itself from the answers, or that the user fixes. Its references recognize it in every source of the
  project, and its suggestions learn from every confirmation and rejection. Voices are not shared
  between projects; a duplicated project takes a copy of them (D253).
- **Clip:** a proposed or published fragment, with a state: pending, approved or
  rejected. The interface calls a pending clip «dudoso» («doubtful», D240). A pending clip shows the model that classified it. After a change of the
  global model, reclassifying a project's pending clips is an explicit action (D22).

## 7. Out of scope until decided

- Processing audio in external services.
- Accounts, cloud sync or community features of its own.
- General audio editing beyond trimming, splitting and joining clips, and the phrase composer's montage (N2).

## 8. First-version acceptance (D49)

The first version is accepted when two real projects work end to end:

- one with a local audio or video source, such as Mandalorian;
- one with a link source, such as Escape from Tarkov.

End to end means from the source to a `.cvo` imported into Overlay and listened to by
me, without blockers. The slices that lead there are in the
[roadmap](../../crossvoice-clipper/ROADMAP.md).
