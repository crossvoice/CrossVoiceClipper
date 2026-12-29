![Animation: asking for lines and building one in the Compositor](images/demo-compositor-en.gif)

The Compositor makes **composed lines**: new lines a character never said whole, built only from parts of what they really said in your sources. Clipper can compose them on its own at the end of an extraction, or you can ask for them in the project's **Compositor** tab. Everything runs on your PC, with the local language model.

![The Compositor with three proposals and the character's inventory](images/157C-composer-en.png)

## What a composed line is

- Each **piece** of a composed line is something the character said in one of your sources. Clipper never puts a word in their mouth that they did not say.
- Automatic composition joins parts of one same scene that sound alike, from two to four. In the Compositor, the pieces are runs cut where a real pause falls before and after them, and they can come from any source.
- Only phrases whose voice Clipper recognizes for sure as the character are used, plus any clip you published with that character. A phrase with a doubtful voice is left out, so another character's words don't end up in their mouth.
- A composed line is always marked as composed: **Composed** in the Library, `composed` in the exported catalog and `_compuesta` in the file name.
- It reaches the Library as **doubtful**, and it is never published by itself. You listen to it and approve or reject it like any clip (see [The Library](The-Library)).

The first time you turn composition on, Clipper reminds you that composed lines are not things the person said: don't present them as real, and keep in mind that sharing them can be against the law where the person has rights over their voice. The marks help you tell composed lines from real ones in your own Library and exports; anyone can remove them, so they are not a protection.

## Automatic composition

When **Automatic composition** is on, Clipper composes lines for every character and every active category once the project's files are extracted. It is off by default; turn it on in [Settings](Settings), or for a single project in **Project settings**.

![The Composed lines row after the files in the Extraction tab](images/155A-composition-en.png)

- In the [Extraction](Extraction) tab, the **Composed lines** row comes after the files, with its stages **Inventory**, **Propose**, **Montage** and **To the Library**. Below it, **Composition by character** shows each character's words, cuttable runs and lines so far.
- Clipper looks for sentences a character said in one same scene, less than a minute apart, and keeps the pairs that sound alike in tone, pitch, volume and background. It joins them in two ways: two whole sentences with a pause between them, as long as that character's own, or two sentences that share a word, going from one to the other inside it.
- A line can have up to four parts, and also a word the character said alone, like *Absolutely*, before, after or between its sentences. Every part has to sound like the others, not only like the ones it touches. A line made only of loose words is not composed.
- The language model reads the possible lines and chooses the ones that make sense. It reads the ones of more than two parts twice, and only the ones that pass both times stay. Of the same words in another order, one is made. Each goes to the category whose description it meets or, when it meets none, to the one a sentence it is made of already has. The ones that fit none, or find no room in theirs, don't go to the Library: they stay in the Compositor's [inventory](#the-inventory).
- When they are made, the ones said over loud noise, the joins that would be heard and the ones that, listened to again, no longer say their text are left out.
- It makes up to the **Lines per category** set in Settings for each character and category. Lines that nearly repeat another are left out.
- A project made of loose single-line audio files has no scenes, so it gets no automatic lines. You can build them yourself in the Compositor.
- Rejecting a composed line frees its place, and Clipper composes another for that character and category.
- **Compose again**, on the **Composed lines** row, removes the doubtful lines of automatic composition, the ones an earlier version of Clipper made included, and composes new ones. Under **Whose lines** you choose **Every character** or one character. Approved and rejected lines, the lines you sent from the Compositor and every real clip stay. You can ask for it once every file is extracted, also while Clipper composes or is paused; when paused, it resumes by itself.
- **Show the model** on that row shows the lines the local model read in this session, with their score, and why each one was used or left out.

## Asking for lines

Open the project's **Compositor** tab. Under **Ask the local model for lines**:

1. Choose the **Character**.
2. Under **What you want it to say**, describe the line, for example a joke or a way to say goodbye.
3. Press **Propose**.

![The live console of the local model while it proposes lines](images/168A-composer-live-en.png)

While the model works, the panel shows its live console: each round, each idea and line it writes, and each line's outcome or review score with its reason, in English. Above it you see the round, the time and how many good lines it has so far.

When it finishes, the **Proposals** appear. Each one shows its pieces underlined, the model's own review score out of 10 with its reason, and how many pieces it has. For each proposal:

- ▶ plays it.
- **Adjust** opens it in the editor (see below).
- **To the Library** saves it as doubtful and without a category: you choose the category when you publish it.

**More** asks for other lines for the same request.

### While a request runs

![The project banner while a request is paused](images/composer-banner-paused-en.png)

Composing and extracting take turns on the graphics card. While **Propose** works, the project banner shows the request (for example «Composing · round 2 of 3») with **Pause** or **Resume** and **Cancel**, on every tab. An extraction that was running waits paused, and continues by itself when the request ends.

- **Pause** stops the model at once and frees the graphics card. **Resume** asks the model again for the step it cut; earlier rounds are kept.
- **Cancel** drops the request: no lines are proposed.

## The editor

![The editor with two pieces and a missing word](images/158A-editor-en.png)

**Adjust**, or **Write the line myself** at the foot of the panel, opens the editor in place of the proposals.

- **Line**: change the text, or type your own, and press **Montage**. Clipper cuts it into runs the character said between pauses.
- **Pieces** lists each piece with its source and time. The arrows change the take: when the character said the same words in several places, each place is a take, cleanest first, with its **Clean** percentage. ▶ plays the piece alone.
- **Replacements** lists a piece's other takes with their score; **Use** puts one in its place.
- A word the character never said between pauses is marked in red, and the line can't be saved while it is there. Change it, look for it in the inventory, or, when the character did say it inside a longer run, choose **Use** on one of the runs listed under it: the run takes the place of those words.
- **Listen** plays the whole line, and **To the Library** saves it as doubtful and without a category. **Back to the proposals** returns to the list.

### Edges

![Dragging a piece's edges on its waveform](images/162C-edges-en.png)

**Edges** on a piece opens its waveform, in the style of the Library's clip editor, with **Clip** and **With context**. Drag the blue edges: when you let go, the line is montaged again.

- An edge moves **inwards** freely, as long as the piece keeps a tiny bit of audio.
- In **With context**, an edge moves **outwards** at most 0.5 s past the piece's own edge, so it doesn't take in another phrase.
- **Reset** puts the edges back.

## The inventory

![The inventory with its Lines and Words tabs](images/169A-inventory-en.png)

The panel on the right, or the one below in a narrow window (**Layout** changes it), is the character's inventory: only what can be montaged, as whole lines, runs and, with automatic composition, joined lines.

- **Lines** lists every run, with ▶ and **+** to add it to the line at the cursor. Sort it **shortest first**, **longest** or **A–Z**.
- With automatic composition on, **Lines** also has the **joined** ones: two to four parts the character said in one same scene, put together with a pause or inside a word. A mark below says how each join is made, and **joined first** puts them on top. They are the Library's, except the ones you reject, and the ones that sound right but fitted no category.
- A joined line is added with **+** like any other and plays whole, as it was made: it has no other takes or edges. **Propose** doesn't use them.
- **Words** lists the words cut between pauses; a click adds one to the line.
- The search filters the tab shown.
- **Also show the N words it said only in fluent speech**, at the foot, adds, dimmed, the words the character only said inside connected speech. They can't be used alone.

![The inventory's joined lines, with the mark that says how each was joined](images/D319-inventory-en.png)

![The Words tab grouped by kind](images/171A-words-by-kind-en.png)

In **Words**, the words are grouped by kind: **Nouns**, **Verbs**, **Adjectives**, **Pronouns** and **Others**, each with its count and its colour. The local model sorts them the first time you open the tab, reading each word in a line the character said it in; later it only sorts the new ones. While the project is extracting, the words stay in one list until the extraction is not running.

## Good to know

- Nothing leaves your PC: the model, the inventory and the montage are all local.
- A character appears in the Compositor once they have words said with a sure voice. Extract the project's files first.
- The Compositor needs the local language model; choose or download one on the **Models** page.
- Composed lines are exported only after you publish them, like any clip (see [Exporting](Exporting)).

*[Español](El-Compositor)*
