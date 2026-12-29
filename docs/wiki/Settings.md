Clipper has two kinds of settings: the global **Settings**, shared by all your projects, and each project's own **Project settings**. The **Models** page, also global, chooses the language model.

## Global Settings

Open **Settings** in the side menu.

![The global Settings page](images/161A-settings-en.png)

### Language

The interface language, and also the language clips are translated into. Open the list and type to find a language by its own name, by its name in the interface's language or in English; a click or Enter chooses it, and the change applies at once. Clipper has the 30 languages CrossVoice Overlay has, and in Arabic its windows read right to left. Spanish and English are written by hand; the other languages are translated by a language model and say so in a line under the list until a native speaker has read them. With Qwen4-35B-A3B, the assistant answers in the language you write to it in, whatever you choose here; with Qwen 3.5 4B, only in Spanish and English. Clips extracted before the change get their new translation the next time the extraction queue has nothing else to do. Qwen 3.5 4B translates them only into English, Spanish, French, Italian, both Portuguese, Romanian, Russian, Thai, Vietnamese, Indonesian and both Chinese: in the other languages each clip keeps its original text until you use Qwen4-35B-A3B.

### Background noise reduction

Cleans the music and noise behind the voice before a clip is cut. It is **On** by default. Each project can follow it or change it (see below). With it off, clips with background noise wait as doubtful in the Library.

### Even out the volume of clips

Makes every clip sound equally loud, when you listen to it in the Library and when you export it: clips cut quiet are raised and clips cut loud are lowered. Each clip's original audio does not change, so with it off they sound again as they were cut. It is **On** by default and also applies to the clips you already had. Each project can follow it or change it (see below).

After you change it, the next export writes the files again with the new volume and the same names. A `.cvo` you already imported into Overlay does not change until you export it and import it again.

### Even out the tone of clips

Makes the clips of one character sound more alike when you listen to them in the Library and when you export them. Each scene colours a voice its own way: thin and sharp in one, deep and boomy in another. Clipper measures each clip's tone and brings it, with an equalizer, closer to the character's usual tone. In a composed line it does so piece by piece. It is **Off** by default and applies to every project.

- It does not remove the echo of a room (the setting below is for that), nor turn a whisper into a shout.
- A very short clip is corrected less, because it says little about how its scene sounds.
- The character needs at least five phrases of a second or more. Special sounds, such as a laugh, stay as they are.
- Each clip's original audio does not change: with it off they sound again as they were cut.
- With context, or while you change a clip in the editor, you hear the source's audio with its original tone.

The first time you play or export a character, Clipper takes a moment to measure its tone. After you turn it on or off, the next export writes the files again under the same names.

### Remove the room's echo from clips

Clips cut from now on sound drier, as if recorded up close, so those from different places sound more alike. It is **Off** by default and applies to every project.

- The first time you turn it on, Clipper downloads its model (118 MB). Until it is on your PC, clips are cut with their echo; the download is in **Models**.
- It works when a clip is cut: when extracting, when you move a clip's edges and in the lines composed from then on. The clips you already have do not change. To make the automatic ones again without echo, use **Extract the whole Library again** (see [The Library](The-Library)); **Extract again** on a single source makes its doubtful clips again and keeps the published ones.
- The difference is usually small. The more the room rings, the clearer it is.

### Automatic composition

Composes new lines for each character and category when an extraction ends, by joining parts the character said in one same scene that sound alike. They reach the Library as doubtful and are always marked as composed (see [The Compositor](The-Compositor)). It is **Off** by default, and each project can follow it or change it (see below). The first time you turn it on, Clipper explains what composed lines are before you go on.

### Lines per category

The most composed lines for each character and category. At least 3; 100 by default. It is available only with automatic composition on, and it also sets how many lines a request in the Compositor proposes.

### Strictness when recognizing a voice

The starting point for each new voice you create: **Very lenient**, **Lenient**, **Normal**, **Strict** or **Very strict**. A stricter setting lets fewer clips of another person in, but misses more of the character's own lines. A more lenient one finds more of the character's phrases but sends more clips to review.

Select **Customize** to set **Minimum similarity** and **Lead over other voices** yourself. Each voice then adjusts its own strictness from your answers in [Voices](Voices).

### Maximum clip length

No clip goes beyond it, when extracting or when trimming in the Library. From 2 to 30 s, 10 s by default. It applies to new extractions.

### Library folder

The folder that holds one subfolder per project. To change it:

1. Select **Change…** and choose or type the new folder.
2. Choose what to do with your projects:
   - **Move them to the new folder**: they are copied, checked and only then removed from the current folder.
   - **Leave them where they are and use the new folder as it is**: you see the projects the new folder already has; the current ones stay where they were and you can switch back whenever you want.
3. Confirm with **Move and change** or **Use this folder**.

If a project with the same name already exists in the new folder, Clipper tells you so; rename it or choose another folder. If a move fails, everything is put back where it was.

### Space

How many projects you have, the space they use and the free space on the drive. **Open in Explorer** opens the library folder (on Linux, **Open in the file manager**).

### Export folder

Where every export goes, with a folder per project and another per profile inside. Select **Change…** to pick another one. Changing it doesn't move what was already exported. See [Exporting](Exporting).

### Help

**View diagnostics** opens the diagnostics window (see [Troubleshooting and reporting](Troubleshooting-and-reporting)), and **View licenses** shows the license of Clipper and of each component of other authors it includes or downloads.

## The Models page

![The Models page during the download](images/21A-models-downloading-en.png)

Open **Models** in the side menu. Models are shared by every project.

- **Active language model**: the model that classifies and translates the phrases, with your graphics card and how much GPU memory it uses. **Load now** loads it in advance (otherwise it loads when an extraction starts, when you ask for lines in the Compositor or when you ask the assistant) and **Free memory** unloads it, for example before playing a game.
- **Extra memory**, in the same strip: how much of the PC's memory (RAM) the model may use to avoid reading its instructions again with every batch of phrases. With more memory it classifies a little faster; with less, more RAM stays free for other programs. 2 GB is recommended. With less, the assistant takes longer to start answering: up to twice as long when the model doesn't fit entirely on your graphics card. More only makes a difference, a small one, while extracting in that same case. If the model is already loaded, the change applies the next time it loads.
- **The assistant's lookups**, below it: how many times the assistant looks at most before it asks you whether to go on: 30, 50, 100, 200 or **No limit**. It holds for your projects and for the internet, each with its own count. With **No limit** it stops with **Stop** or when it finds nothing new. Images are apart: 10 fit in one question.
- **Language model**: one is used at a time. The recommended ones have been tried by the CrossVoice team; select **Download and use** or **Use** to switch. With less than 32 GB of system memory, Clipper marks the lighter one as **Suggested for this PC**. When a model doesn't fit entirely on your card, it says so: part of it will run from system memory and extraction will be about 4 times slower. **Remove** deletes a model's copy to free space.
- **There is a new recommended model**: when a new version of Clipper recommends another model and your PC has the memory for it, it is offered once as Clipper opens. With **Download and use** you keep the current one until the download finishes; with **Not now** nothing changes, and you can switch here whenever you like.
- **Already have another model?**: **Import model…** uses a `.gguf` language model that is already on your PC. It has not been tried by CrossVoice, so results may vary.
- **Included with this version of Clipper**: the model engine, the audio models (transcription, voice recognition, special sounds, noise reduction) and the tools that copy audio and download links. They arrive and are updated with each version of Clipper; you don't choose them.

After changing the language model, doubtful clips can be reclassified with the new one from [The Library](The-Library).

## Project settings

Open a project and select the **Project settings** tab.

![A project's own settings](images/33B-project-settings-en.png)

### Template

The project's categories come from a template and follow its changes. **Change template** shows the other templates and what the change does; after it, all the new template's categories are on. Templates and categories are created and edited in **Categories** in the side menu (see [Categories and templates](Categories-and-templates)).

### Category switches

Turn each of the template's categories on or off for this project. Hover over a category to see what it looks for. **Turn all on** switches them all on again. At least one stays on, and a category added to the template later starts on.

Clips of a category you switch off are not exported.

### Audio

**Background noise reduction** for this project only: **As in Settings**, **On in this project** or **Off in this project**.

**Even out the volume of clips** for this project only, with the same three choices: **As in Settings**, **On in this project** or **Off in this project**.

### Composition

**Automatic composition** for this project only, with the same three choices: **As in Settings**, **On in this project** or **Off in this project**.

*[Español](Ajustes)*
