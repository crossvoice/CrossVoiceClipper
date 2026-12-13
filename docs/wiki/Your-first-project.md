A project is one library of clips: its sources, its characters and the categories it looks for. This page takes you from an empty project to sources that are ready for the [Voices](Voices) step. Check the categories first ([Categories and templates](Categories-and-templates)): the project starts from one of their templates.

![Animation: creating a project and adding sources](images/demo-proyecto-en.gif)

## Create a project

![The Create project window with the category templates](images/13A-create-en.png)

1. On the **Projects** page, press **Create project**.
2. Write a **Name**. The cover is generated from its initials, and you can rename the project later with **Rename**.
3. Under **Category template**, choose what the project looks for:
   - **Game communication** (built-in): short game calls such as yes, no, help or sorry, plus laughter, crying, screams and effort.
   - **Squire Boy** (built-in): the commands of CrossVoice Overlay's Squire Boy Profile.
   - Any template of your own, marked **Yours**.
4. Press **Create project** (or Enter).

While you have no project, the **Projects** page itself has the name and the template, with **See the templates in Categories** to go back to them; **Create the first project** in Categories opens it with that template already chosen.

The project gets its own folder inside your library folder, with the same name, so two projects can't share a name. You can change the template and turn single categories off later in **Project settings** (see [Categories and templates](Categories-and-templates)).

## Add sources

Open the project's **Sources** tab and press **Add source**. You can add:

- **Files**: video or audio files. Each file is a source.
- **Folder**: its videos and audio. The folder is marked **watched**: while Clipper is open, new files that appear in it are added on their own.
- **Link**: one YouTube or Twitch video. Clipper checks the link and downloads only the audio.

You can also drop files or folders on the page, or paste a link.

Good to know:

- Clipper copies only the audio into the project. Your original files are never touched, also when you remove a source.
- Playlists, live streams and protected videos can't be added.
- If a file has several audio tracks (for example, several languages), Clipper asks which one has the voices you want.
- A file whose audio is the same as a source already in the project is not added again.
- **Preview and range**, in a source's **...** menu, lets you listen to it and use only a part of it.

### Files that leave a watched folder

The project keeps its own copy of each file's audio, so a file you move out of a watched folder is still used. Its row says **No longer in the folder**, and the folder's row counts them. Unfold the folder to filter its episodes by **All**, **In the folder**, **No longer there** or **Excluded**, tick the ones you want (Shift+click selects a range), and choose:

- **Keep and stop telling me**: they stay as they are, without the notice.
- **Exclude from the project…**: they are no longer prepared or extracted, their voices don't count, and they are not copied again if they come back. Their phrases and clips are kept, and **Include again** undoes it.
- **Remove from the project…**: their audio copy, phrases and clips, published ones too, are deleted, with the composed lines that use their pieces. This can't be undone.

## Preparation starts on its own

![The Sources tab with the preparation of each file](images/53A-preparacion-en.png)

As soon as a source is added, Clipper detects its language and prepares it in the background, one file at a time: it transcribes it, analyzes the voices and detects special sounds. The **Preparation** column shows each file's progress, and **Voices heard** shows who has been recognized so far.

- Check the **Language** column. If the detected language is wrong or uncertain, change it there.
- You don't have to wait for every file: the samples for the Voices tab show up as soon as the first file is prepared.
- Only the open project is prepared. If you open another project, the work stops and continues when you come back.
- If the models are still downloading after the first start, your sources wait and start by themselves when the download finishes.
- A file that shows **Couldn't be prepared** can be tried again with **Retry** in its **...** menu.

## The project tabs

- **Summary**: the project's next step, its voices and its clips at a glance.
- **Sources**: what you add and how its preparation goes.
- **Voices**: who speaks in the sources. See [Voices](Voices).
- **Extraction**: the queue that turns sources into clips. See [Extraction](Extraction).
- **Library**: every clip, to review and edit. See [The Library](The-Library).
- **Compositor**: new lines made from what each character said. See [The Compositor](The-Compositor).
- **Export**: a CrossVoice Overlay Profile or audio files. See [Exporting](Exporting).
- **Project settings**: the template, the categories that are on, the noise reduction and the automatic composition for this project.

## What can go wrong

- **A name is refused**: another project already uses it, or it holds characters a folder name can't hold.
- **A link is refused**: it is a playlist, a live stream or a protected video. Use the link of a single video.
- **Nothing is prepared**: check the **Models** page; preparation needs the models from the [first start](First-start).

*[Español](Tu-primer-proyecto)*
