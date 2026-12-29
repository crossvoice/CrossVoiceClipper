Exporting turns the published clips of a project into something you can use: a CrossVoice Overlay Profile (`.cvo`) ready to import, or a folder of audio files with a catalog for any other application. You export from the project's **Export** tab, with an export profile that says the target and the audio format.

![Animation: exporting a .cvo and an audio folder](images/demo-exportar-en.gif)

## Export profiles

Export profiles are shared by every project. You see them all in **Export** in the side menu.

![The export profiles table](images/82B-profiles-en.png)

Four come built in and can't be edited:

| Profile | Target | Audio |
| --- | --- | --- |
| **CrossVoice Overlay** | CrossVoice Overlay (`.cvo`) | Opus with Overlay's parameters, 48 kHz mono |
| **WAV 48 kHz** | Audio folder | WAV, lossless, 48 kHz mono |
| **FLAC** | Audio folder | FLAC, lossless, 48 kHz mono |
| **Opus / OGG** | Audio folder | Opus with Overlay's parameters, 48 kHz mono |

### Creating your own

1. In **Export** in the side menu, select **New profile**, or **Duplicate** on an existing one.
2. Give it a **Name**.
3. Choose the **Target**: an audio folder or CrossVoice Overlay (.cvo).
4. For an audio folder, choose the **Format**: WAV, FLAC, Opus, MP3, OGG Vorbis or AAC (.m4a).
5. For lossy formats, choose the **Quality** (32 to 320 kbps) and the **Sample rate** (48 or 44.1 kHz; Opus is always 48 kHz).
6. Select **Create**.

Exports are always mono, like the clips. File names and the catalog are fixed and can't be changed. Your own profiles can be edited later with **Edit**, or deleted; the folders a deleted profile exported stay where they are.

## Exporting a CrossVoice Overlay Profile (.cvo)

![Exporting a .cvo: the Overlay page it will create](images/81B-export-cvo-en.png)

A `.cvo` always holds **one character on one page**, in Overlay's Classic style:

- Each category switched on in the project becomes a voiceline, and that character's clips in it are its variants.
- A category without clips of that character stays as an empty voiceline you can fill in Overlay.
- If the project has a cover, the Profile gets it, the same for all its characters. **How it will look in Overlay** shows it before exporting, and you can change or remove it in Overlay.
- Shortcuts, appearance and the rest of the Profile are completed in Overlay. Overlay decides how the variants play.

Steps:

1. Open the project and select the **Export** tab.
2. Choose the **CrossVoice Overlay** profile.
3. Choose the **Character**. The list shows how many published clips each one has.
4. Check **What will be generated** on the right: the page, its voicelines and how many variants each one gets, and what **STAYS OUT OR EMPTY**.
5. Select **Export** (the button shows the file name, for example *Export Mando.cvo*).

For another character, export another `.cvo`.

### Importing it into CrossVoice Overlay

1. Select **Open the folder** to find the `.cvo`.
2. In CrossVoice Overlay, import the file. It appears as a new Profile and opens in the Workspace, where you add shortcuts and appearance.

Importing the same `.cvo` again creates another Profile; it doesn't update the one you imported before.

## Exporting audio folders

Choose an audio folder profile (WAV 48 kHz, FLAC, Opus / OGG or one of yours) and, under **Characters**, every character or just one. Then select **Export**.

### File names

Names follow a fixed pattern: `Character_categoryN_text.ext`, for example `Mando_follow3_stay_close.wav`.

- The words of a character or category name are joined, without accents (`Señor Ñu` becomes `SenorNu`).
- `N` is the clip's number within its character and category. A clip keeps its number every time you export.
- The text is the clip's words in lowercase. Special sounds have no text.
- A composed line (see [The Compositor](The-Compositor)) carries `_compuesta` before the extension.

### The catalog

Every audio folder also gets `catalog.json` and `catalog.csv`, with one entry per file: file, character, category, text, translation, source, start and end in the source, duration, approval (by you or by the system), the model that classified it, date and the file's SHA-256 fingerprint. Use them to load the clips into any other app. A composed line's entry is also marked `composed` and lists its `pieces`: the source, start, end and words of each one.

The CSV uses `;` and a decimal comma when Clipper is in Spanish, and `,` and a decimal point in English, so it opens correctly in a spreadsheet.

## Only published clips are exported

Doubtful and rejected clips never go out. Published clips of a category you switched off in the project stay out too. The **STAYS OUT OR EMPTY** box tells you how many. Review doubtful clips in [The Library](The-Library) first if you want them included.

## The loudness of the clips

Clips are exported as you hear them in the Library. With **Even out the clips' volume** on, which is the default, they all sound equally loud, in a `.cvo` and in an audio folder. If you change it in [Settings](Settings) or in **Project settings**, the next export writes the files again under the same names.

The same goes for **Even out the tone of clips**, which is off by default and is changed in [Settings](Settings): clips go out with the tone you hear.

## The export folder

Every export goes to one export folder, inside it a folder per project, and inside that a folder per profile. By default it is `CrossVoice Clipper\Exports` inside your Documents folder (`Exportaciones` with Clipper in Spanish), created with the first export. You change it in [Settings](Settings) (or with **Change** under **Destination**); changing it doesn't move what was already exported. It can't be inside the library folder.

## Exporting again

![Exporting a folder again: what changes](images/81B-export-folder-en.png)

Exporting again with the same profile leaves the folder equal to the Library. Before you export, the preview shows what will change:

- new clips are added;
- clips you edited are written again with the same number;
- files of clips no longer published go to the Recycle Bin;
- the rest stay the same.

Files Clipper didn't write are never touched, and a file you changed outside Clipper is left as it is. A `.cvo` exported again replaces the previous one, which goes to the Recycle Bin.

**PREVIOUS EXPORTS**, in the project's **Export** tab, shows what you have already exported from it. The table of profiles says when each one was used under **Last use**.

## In a narrow or vertical window

In a narrow window or one taller than wide, the **Export** tab goes in one column, in the order things are chosen: the profile, the character and the destination, what will be generated, and the buttons to export and to open the folder; below them, the Overlay page or the changes to the folder, each at its own height. In **Layout**, at the end of the row of tabs, **What will be generated first** puts the preview on top.

## What can go wrong

- **A file is in use**: a catalog open in a spreadsheet or a clip open in a player stops the export before anything changes. Close it and select **Retry**.
- **Cancelling** leaves the folder as it was: new files are written apart and put in place at the end.
- **Another export is running**: only one export runs at a time. Extraction keeps going meanwhile.
- **There are no published clips to export**: approve some clips in the Library first.

*[Español](Exportar)*
