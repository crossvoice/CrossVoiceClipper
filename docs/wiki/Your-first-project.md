A project is one library of clips: its sources, its characters and the categories it looks for. This page takes you from an empty project to sources that are ready for the [Voices](Voices) step. Check the categories first ([Categories and templates](Categories-and-templates)): the project starts from one of their templates.

![Animation: creating a project and adding sources](images/demo-proyecto-en.gif)

## Create a project

![The Create project window with the category templates](images/13A-create-en.png)

1. On the **Projects** page, press **Create project**.
2. Write a **Name**. The cover is generated from its initials; later you can give it an image, and rename the project with **Rename**.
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
- A file whose audio is the same as a source already in the project is not added again. The same episode under another name or in another quality does come in: see [Repeated sources](#repeated-sources).
- **Preview and range**, in a source's **...** menu, lets you listen to it and use only a part of it.
- A folder can hold up to 1,000 audio and video files, more than a whole series. With more, **Add source** says so: choose a subfolder, or add its files in parts with **Files**.
- A folder of Clipper's own library, such as another project's clips folder, can't be a source: Clipper would treat every clip as a new episode. Choose the folder with the original videos or audio.
- A folder with very many files shows folded; unfold it to see its files.

### Files that leave a watched folder

The project keeps its own copy of each file's audio, so a file you move out of a watched folder is still used. Its row says **No longer in the folder**, and the folder's row counts them. Unfold the folder to filter its episodes by **All**, **In the folder**, **No longer there** or **Excluded**, tick the ones you want (Shift+click selects a range), and choose what to do with the selected ones in the folder's **⋯** button. Beside the filter you see how many you have:

- **Keep the selected ones and stop telling me**: they stay as they are, without the notice.
- **Exclude the selected ones…**: they are no longer prepared or extracted, their voices don't count, and they are not copied again if they come back. Their phrases and clips are kept, and **Include the selected ones again** undoes it.
- **Remove the selected ones…**: their audio copy, phrases and clips, published ones too, are deleted, with the composed lines that use their pieces and the voice samples you assigned from them. Clipper tells you first how many there are. This can't be undone.

For a single file, use the **⋯** button of its row or a right click on it: **Exclude from the project…** and **Remove from the project…** act on that file alone, and the red bin of the row under the pointer removes it too. A file you remove does not come in again while it is still in the watched folder; if you want it back, add it with **Add source** > **Files**.

**Remove the whole folder…**, at the end of the folder's **⋯**, removes all its files at once. Your original files are never touched.

### Repeated sources

![The repeated files of a project, in groups](images/214A2-filter-en.png)

Clipper recognizes a repeated file by its audio only when it is exactly the same. The same episode can come in under another name, in another quality, cut, or inside another video, and then it would be prepared and extracted twice. So, once the files are prepared, Clipper compares what is said in them:

- Under a file's name you see what it repeats and how much: the same as another file (the same episode), inside another one (a scene or a short that is already whole in an episode), or holding another one. The share is the part of what the shorter one says that the other says too.
- The copy Clipper would leave out has **Left over**, and the one that stays, **Stays**. The one that stays is the one with the most published clips; if none has any, the one that says the most (the whole one, the one heard best); and if they are still even, the first in the list.
- The folder's row counts how many are left over. Unfold it: the **Repeated** filter groups them: in each frame, the file that stays and its copies under it, one or more. The box above ticks only the ones left over, so one of each stays; if you would rather keep another one, tick them yourself. Then, in the folder's **⋯**, **Exclude the selected ones…** or **Remove the selected ones…**.
- A file or a link you added on its own is excluded from its **...** menu with **Exclude from the project…**, and comes back with **Include again**.
- Excluding deletes nothing: the clips that file already gave stay in the Library and are exported as before. If you want them gone too, use **Remove from the project…**.
- Recaps, clip shows and trailers, which only share parts with other episodes, are not marked: they are not left over.
- A file with nothing transcribed yet is not compared, nor one where hardly anything is said, such as a song. Another dubbing of the same episode is not found either, since it says other words.

You can also ask the assistant: see [The assistant](The-assistant#repeated-sources).

## Preparation starts on its own

![The Sources tab with the preparation of each file](images/41B-sources-en.png)

As soon as a source is added, Clipper detects its language and prepares it in the background, one file at a time: it transcribes it, analyzes the voices and detects special sounds. The **Preparation** column shows each file's progress, and **Voices heard** shows who has been recognized so far.

- Check the **Language** column. If the detected language is wrong or uncertain, change it there.
- You don't have to wait for every file: the samples for the Voices tab show up as soon as the first file is prepared.
- Only the open project is prepared. If you open another project, the work stops and continues when you come back.
- **Pause**, in the project's banner on every tab, holds the copying, the preparation and the extraction of this project until you press **Resume**. Files that were waiting say **Paused**.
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
- **Project settings**: the template, the categories that are on, the noise reduction, the evened-out volume of clips and the automatic composition for this project.

In a narrow window, the tabs that do not fit go under **More**, which shows the open tab's name when it is one of them.

## Give it a cover

A project shows its initials until you give it an image. Point at the open project's cover and click the pencil, or choose **Edit cover…** in its **⋯** button or in its row's in **Projects**.

1. Drop a PNG or JPEG image on the square, paste it with Ctrl+V or press **Choose image…**. It can take up to 16 MB; the original is not changed.
2. Drag it to frame it, and use the mouse wheel or **Zoom** to get closer. **Show whole image** keeps all of it, even if it isn't square.
3. Press **Save cover**. **Remove cover** goes back to the initials.

The cover also goes in the `.cvo` files you export from the project (see [Exporting](Exporting)).

## Duplicate a project

![Choosing the parts a copy of a project takes](images/185A2-duplicate-en.png)

**Duplicate…**, in the **⋯** button of a project's row, with a right click on the row or in the open project's **⋯**, makes another project with the parts you choose. Use it to try another template on the same episodes, or to keep a project as it is before a large change.

1. Type the copy's **Name**, or keep the one it proposes.
2. Tick what it takes:
   - **Sources**: with their audio, language and preparation, so nothing has to be transcribed again. A watched folder is watched in both projects.
   - **Project settings**: the template with the categories that are on, the cover, the noise reduction, the volume of clips and the composition. Without them, you choose the copy's template right there.
   - **Confirmed voices**: the characters with their references, your answers and their strictness. They go only with the sources.
   - **The Library's clips**: with your review and the Compositor's lines. It starts unticked and needs the other three parts; without them, the copy makes its clips when you press **Extract** in it.
3. Press **Duplicate**. When it is done, **Open the copy** takes you to it.

The original doesn't change, and if it was working, it goes on. On one drive both projects share the audio files, so the copy takes little room; deleting one doesn't affect the other. Exports are not copied.

## Open, rename or delete a project

In **Projects**, a click on a row opens the project, and **Search for a project** finds it by name. The **⋯** button at the end of each row, or a right click on the row, opens **Open**, **Rename**, **Edit cover…**, **Duplicate…**, **Open folder in Explorer** and **Delete project…**; the red bin on the row you point at deletes it too. A deleted project's folder goes to the Recycle Bin after a confirmation. **Delete project…** inside a project closes it first, so its work stops.

The keys work too, with a row chosen: Enter opens it, F2 renames it and Delete deletes it, with the same confirmation.

## What can go wrong

- **A name is refused**: another project already uses it, or it holds characters a folder name can't hold.
- **A project's copy doesn't fit**: the dialog says how much it will take and how much is left. Leave the clips out, or free up space on the library's drive.
- **A link is refused**: it is a playlist, a live stream or a protected video. Use the link of a single video.
- **Nothing is prepared**: check the **Models** page; preparation needs the models from the [first start](First-start).

*[Español](Tu-primer-proyecto)*
