The Library is where every clip of a project lives. Clips that passed every check are published on their own; doubtful ones wait there as pending until you look at them. You review, fix and approve them in the same tab: there is no separate review screen. Open a project and select the **Library** tab.

![Animation: reviewing clips in the Library](images/demo-biblioteca-en.gif)

## Pending, published and rejected

Each clip has one state:

- **Published**: ready to export. It passed every check, or you approved or edited it.
- **Pending**: waiting for you. The table's **State** column says why, for example "Doubtful voice", "The category isn't clear", "Doubtful edges" or "Sound: unsure whose it is".
- **Rejected**: you rejected it. It is never exported and never comes back with a later extraction, but you can recover it.

Only published clips are exported (see [Exporting](Exporting)).

## Filters and search

Above the table:

- **All**, **Published**, **Pending** and **Rejected**, each with its count.
- **All characters** and **All categories** to narrow the list to one character or one category.
- **Phrases and sounds**, **Phrases** or **Special sounds**.
- **Search the text or the translation**: finds a clip by its words, ignoring capitals and accents.

The divider between the table and the editor drags both ways, so you can make either side wider. Its position is kept.

## The clip editor

![The Library with a pending clip open in the editor](images/71A-editor-pendiente-en.png)

Choose a clip in the table and the editor on the right shows it: its text, its source and time, its length, the model that classified it, its waveform, its character and category, and **HOW IT WAS DECIDED**, the checks it passed or failed.

### Listen with context

1. Select **Listen** to hear the clip.
2. Select **With context** to see and hear what comes before and after it: 5 s on each side.
3. Use **‹** and **›** (**Add 5 s before** / **Add 5 s after**) to see more, up to 30 s around the clip.

### Trim

Drag the blue edges of the waveform to make the clip shorter. In **With context** you can also make it longer, into the audio around it, as long as it stays within the maximum clip length set in [Settings](Settings).

![Trimming a clip with its context](images/72-recortar-con-contexto-en.png)

### Split

1. Place the playhead where you want the cut and select **Split here**. A cut mark appears.
2. Drag a mark to move it, or right-click it to remove it. **Remove the cuts** removes them all.
3. Each fragment gets its own row with its character and category.
4. Select **Approve the N fragments** to save them as separate clips.

### Join

**Join with the next** joins the clip with the next clip of the same source. It works only when the next clip starts at most 1.5 s later, is the same character, is the same kind (two phrases or two sounds) and the two together stay within the maximum length. When it cannot join, the button is disabled and tells you why. **Separate again** undoes the join before you save it.

### Change the character or category

Use the **Character** and **Category** lists. A clip needs both to be approved; for a sound whose owner is not known yet, the editor asks you to choose who it is.

### Approve, skip or reject

- **Approve and next** publishes the clip with your changes and moves to the next one.
- **Skip** leaves it pending and moves on.
- **Reject** sends it to **Rejected**. Unsaved changes to that clip are dropped.
- On a published clip, **Save changes** stores your edits.

Your edits to a pending clip are a draft until you approve it. If you leave a clip, the project or Clipper with a draft, Clipper asks whether to discard it. If a save fails, your changes stay with **Retry** and **Discard the changes**.

Saving a trim or split of a clip whose background noise was cleaned can take a few seconds, because the noise is cleaned again on the graphics card.

### Undo

**Undo** (with the number of steps) reverses the last saved change of that clip, one at a time. It also works after you close and reopen Clipper; the history is kept for 7 days.

## Recovering rejected clips

![A rejected clip with its Recover button](images/73-rechazados-en.png)

1. Select **Rejected**.
2. Choose the clip.
3. Select **Recover**. It becomes pending again, and you can approve it.

## Reclassifying pending clips after a model change

If you change the active language model in **Models**, or edit the text of a category, some pending clips were classified with the old one. The Library then shows a notice with **Reclassify**. You can also use the project's **⋯** button (**More actions**) while the Library is open and choose **Reclassify the pending clips…**.

Reclassifying keeps each clip's edges and character and asks the active model again. The clips that are now confirmed publish by themselves; the rest stay pending with their new reason. Clips you reviewed are not touched. It runs only in the open project.

## Extracting the whole Library again

To redo every clip of a project, for example with a new model, use **⋯** > **Extract the whole Library again…**. The confirmation always offers two choices:

- **Keep what you reviewed**: clips you approved, edited or rejected stay as they are; only the automatic ones are made again.
- **Delete everything**: every clip is deleted with its audio, including the ones you reviewed, and the sources are extracted again. This can't be undone.

Select **Extract again** to start. Clipper first loads the language model to check that it works; if it cannot load, it says why and nothing is deleted. Progress shows in the [Extraction](Extraction) tab.

## Tips

- An extraction or a reclassification never changes what you approved, edited or rejected.
- A rejected clip stays rejected even if you extract its source again.
- Corrections you make do not train Clipper.

*[Español](La-Biblioteca)*
