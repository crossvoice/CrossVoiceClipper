The Library is where every clip of a project lives. Clips that passed every check are published on their own; doubtful ones wait there until you look at them. You review, fix and approve them in the same tab: there is no separate review screen. Open a project and select the **Library** tab.

![Animation: reviewing clips in the Library](images/demo-biblioteca-en.gif)

## Doubtful, published and rejected

Each clip has one state:

- **Published**: ready to export. It passed every check, or you approved or edited it.
- **Doubtful** (**● Doubtful**): waiting for you. The table's **State** column says why, for example "Doubtful voice", "The category isn't clear", "Doubtful edges" or "Sound: unsure whose it is".
- **Rejected**: you rejected it. It is never exported and never comes back with a later extraction, but you can recover it, or delete it for good.

Only published clips are exported (see [Exporting](Exporting)).

## Filters and search

Above the table:

- **All**, **Published**, **Doubtful**, **Rejected** and **Composed**, each with its count. **Composed** shows only the composed lines (see [The Compositor](The-Compositor)).
- **All characters** and **All categories** to narrow the list to one character or one category.
- **Phrases and sounds**, **Phrases** or **Special sounds**.
- **All reasons** lists the reasons the doubtful clips have, such as "Doubtful voice" or "The category isn't clear", and keeps the clips with the one you choose. A clip can have several reasons; the **State** column shows the first.
- **Search the text or the translation**: finds a clip by its words, ignoring capitals and accents.

Below the editor, **Published by category** shows how many published clips each active category has: the ones a `.cvo` would hold. With **All characters** it adds them all up; choose a character and it counts theirs. Click a category to see only its clips; **All categories** brings them all back.

The divider between the table and the editor drags both ways, so you can make either side wider. Its position is kept.

## Sorting the table

![The Library sorted by a column, with its arrow](images/227A-library-order-en.png)

Click a column's header (**Clip**, **Character**, **Category** or **State**) to sort the table by it: one click sorts it from A to Z, another from Z to A, and a third goes back to **Newest first**, the usual order, with the latest extracted at the top. The column that sorts has an arrow, and hovering over a header shows what the next click will do.

- **Clip** sorts by the clip's words, ignoring capitals, accents and the marks at the start, such as "¡" or "¿". Sounds without words go after them.
- **Character** and **Category** sort by name. Clips without a character or a category always go last.
- **State** puts the doubtful clips first, together by their reason, and then the published ones; the second click puts the published ones first.

The order applies to what the filters show and stays when they change or when you search. Each project keeps its own, also when Clipper closes, and the browser shows the same. If a change moves a clip, for example approving it while the table is sorted by **State**, the clip goes to its place and **Approve and next** goes on with the one that was below it.

## Clips and Coverage

**Clips**, at the top left, is the table this page describes. **Coverage** shows instead which categories each character has.

![The Coverage view with the clips of one cell](images/156B-coverage-en.png)

- Each row is a category and each column a character.
- Each cell reads, for example, «9 +4 +38»: the character's published real clips in that category, **+** its doubtful real clips (in amber) and **+** its doubtful composed lines (in violet). The legend at the top says the same.
- Click a cell to see its clips on the right, all but the rejected ones. A composed line can be approved or rejected right there; a doubtful real clip is reviewed in **Clips**.

## The clip editor

![The Library with a clip open in the editor](images/71A-library-en.png)

Choose a clip in the table and the editor on the right shows it: its text, its source and time, its length, the model that classified it, its waveform, its character and category, and **HOW IT WAS DECIDED**, the checks it passed or failed.

If the project evens out the volume of clips (see [Settings](Settings)), a blue tag says how much the clip is raised or lowered, for example «Volume evened out · +21 dB». You hear it that way, with context too, and it is exported that way. If Settings also evens out the tone, the clip is heard and exported with its tone evened out; with context, with the source's.

Under the checks, a phrase also shows the local model's own reasons, in English as it wrote them: **Model: «…»**, why it chose the category, and **Check: «…»**, what its check of that category said. Clips classified before Clipper kept these reasons say «No reason kept: it was classified before this version»; they get them when you reclassify them or extract them again. If you choose another category by hand, the reasons are no longer shown, since they explain the model's choice.

### Listen with context

1. Select **Listen** to hear the clip. If you click on the waveform first, it starts at that point. When it ends or you stop it, the playhead goes back to the start of the trim, and the next time it starts from there.
2. Select **With context** to see and hear what comes before and after it: 5 s on each side. If the clip's background noise was cleaned, you hear it cleaned with its context too, as it will be saved.
3. Use **‹** and **›** (**Add 5 s before** / **Add 5 s after**) to see more, up to 30 s around the clip.

### Trim

Drag the blue edges of the waveform to make the clip shorter. In **With context** you can also make it longer, into the audio around it, as long as it stays within the maximum clip length set in [Settings](Settings). The playhead goes with the edge, so **Listen** plays the clip as you left it, and cleaned if its noise was cleaned. A click on an edge, without dragging it, puts the playhead there and trims nothing: that is how you put it right at the start of the trim. The edge only moves when you drag it.

![Trimming a clip with its context](images/72-context-en.png)

### Split

1. Place the playhead where you want the cut and select **Split here**. A cut mark appears. If you listen before cutting, the playhead goes back to the start of the trim: click again where you want the cut.
2. Drag a mark to move it, or right-click it to remove it. A click on a mark, without dragging it, puts the playhead there. **Remove the cuts** removes them all.
3. Each fragment gets its own row with its character and category.
4. Select **Approve the N fragments** to save them as separate clips.

### Join

**Join with the next** joins the clip with the next clip of the same source. It works only when the next clip starts at most 1.5 s later, is the same character, is the same kind (two phrases or two sounds) and the two together stay within the maximum length. When it cannot join, the button is disabled and tells you why. **Separate again** undoes the join before you save it.

### Change the character or category

Use the **Character** and **Category** lists. A clip needs both to be approved; for a sound whose owner is not known yet, the editor asks you to choose who it is.

### Approve, skip or reject

The buttons are just below the character and the category:

- **Approve and next** publishes the clip with your changes and moves to the next one.
- **Skip** leaves it doubtful and moves on.
- **Reject** sends it to **Rejected**. Unsaved changes to that clip are dropped.
- On a published clip, **Save changes** stores your edits.

Your edits to a doubtful clip are a draft until you approve it. If you leave a clip, the project or Clipper with a draft, Clipper asks whether to discard it. If a save fails, your changes stay with **Retry** and **Discard the changes**.

When you save a trim or split of a clip whose background noise was cleaned, the noise is cleaned again on the graphics card. Clipper gets the cleaning ready as soon as you show a cleaned clip, so saving usually takes less than half a second; only right after Clipper opens can it take a few seconds more.

### Undo

**Undo** (with the number of steps) reverses the last saved change of that clip, one at a time. It also works after you close and reopen Clipper; the history is kept for 7 days.

## Composed lines

![A composed line open in the editor, with its pieces and edges](images/156A-composed-en.png)

A composed line carries the **Composed** mark in the table and arrives doubtful, with the reason «Composed: listen to it before publishing it». Its editor shows:

- **Composed line · N pieces**, and whether it was proposed by the model, asked for in the Compositor or written there.
- Each piece with its source, its time and the phrase it was cut from. In the ones that come from the Compositor, the arrows (**Previous take** / **Next take**) change the take, cleanest first. ▶ plays the piece alone.
- In a line of automatic composition, each piece after the first says how it was joined: with a pause, or inside a word. All come from the same scene, so they have no other takes and no edges to drag.
- **Edges** on a piece of the others, to drag its edges on its waveform, as in the Compositor: inwards freely, outwards at most 0.5 s in **With context**. The line is montaged again when you let go.
- A reminder that the character never said the whole line, and that it is exported with `composed` in the catalog and `_compuesta` in the name.
- **Category**: a line sent from the Compositor has none («Composed: choose its category when publishing it»); choose one before **Approve and next**.
- **Adjust in the Compositor** opens it in the Compositor's editor.

Approving and rejecting work as for any clip. See [The Compositor](The-Compositor).

## Recovering rejected clips

![A rejected clip with its Recover button](images/73-rejected-en.png)

1. Select **Rejected**.
2. Choose the clip.
3. Select **Recover**. It becomes doubtful again, and you can approve it.

## Deleting rejected clips

A clip you do not want even among the rejected ones can be deleted for good. Only rejected clips are deleted, so none goes without your having decided it twice.

- One: open it in **Rejected** and select **Delete**, beside **Recover**.
- All at once: with the **Rejected** filter on, the button on the right of the bar deletes the ones you see. If you filtered by a character or a category, or searched for something, only those.

Clipper asks first, with how many there are. Their audio goes to the Recycle Bin, but it can't be undone in Clipper, and extracting the source again does not bring them back. What you had already exported stays in its folder until the next export.

## Reclassifying doubtful clips after a model change

If you change the active language model in **Models**, or edit the text of a category, some doubtful clips were classified with the old one. The Library then shows a notice with **Reclassify**. You can also use the project's **⋯** button (**More actions**) while the Library is open and choose **Reclassify the doubtful clips…**.

Reclassifying keeps each clip's edges and character and asks the active model again. The clips that are now confirmed publish by themselves; the rest stay doubtful with their new reason. Clips you reviewed are not touched. It runs only in the open project.

## Extracting the whole Library again

To redo every clip of a project, for example with a new model, use **⋯** > **Extract the whole Library again…**. Under **Whose clips** choose **Every character** or one character. The confirmation offers three choices:

- **Keep what you reviewed**: clips you approved, edited or rejected stay as they are; only the automatic ones are made again.
- **Only cut again**: nothing is extracted. Each clip keeps its text, its category and your decision, and only where it starts and ends is adjusted, following the voice. It is for clips extracted with version 1.2.0 or earlier, which were cut at a fixed distance from the words. The ones you cut, split or joined by hand, the rejected ones, sounds and composed lines don't change. The cut they had is not kept.
- **Delete everything**: every clip is deleted with its audio, including the ones you reviewed, and the sources are extracted again. This can't be undone. It starts from nothing, so the clips you had deleted can come out again too.

**Delete everything** is only for every character. If you keep what you reviewed of one character, their lines are extracted again in every source, including the phrases now recognized as theirs after you confirmed more of their voice, and their automatic clips are replaced. Other characters' clips and composed lines are not touched.

Select **Extract again**, or **Cut again**, to start. To extract, Clipper first loads the language model to check that it works; if it cannot load, it says why and nothing is deleted. Progress shows in the [Extraction](Extraction) tab.

## In a narrow or vertical window

In a window taller than wide, such as a monitor turned upright, the table goes on top at the whole width and the editor below it; drag the line between them to give one or the other more height, and Clipper remembers it. When the window is too narrow for the editor beside the table but wider than tall, the list and the clip are shown one at a time: click a clip to open it in the whole page, and **Back to the list**, **Previous** and **Next** take you back or to the clip beside it. In a narrow table, each clip's state shows under its text, and in a low window the whole project page scrolls so the list still shows clips.

**Layout**, at the end of the row of tabs, chooses how the two panels are placed: **By the window**, **Side by side** or **One above the other**, and whether **The list first** or **The clip first**. Clipper remembers it for this page; where they do not fit side by side, they go one above the other.

## Tips

- An extraction, a reclassification or a composition never changes what you approved, edited or rejected.
- A rejected clip stays rejected even if you extract its source again.
- Corrections you make do not train Clipper.

*[Español](La-Biblioteca)*
