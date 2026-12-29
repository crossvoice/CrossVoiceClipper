Extraction turns your prepared sources into clips. Clipper looks in each source for the phrases and sounds that fit your categories, cuts them, checks them, and either publishes them or leaves them for you to review in [the Library](The-Library).

![Animation: an extraction from start to end](images/demo-extraccion-en.gif)

## Before you start

Open the **Extraction** tab. Before the first run it shows what will be used: the prepared sources, the recognized characters, the active categories and whether noise reduction is on, plus an estimate of the time on your graphics card.

**Extract** is available when:

- at least one source is prepared;
- at least one character is recognized (see [Voices](Voices));
- the audio models and the language model are installed (see the **Models** page).

Tip: the better Clipper knows each voice, the more clips publish by themselves. The **Voices** tab tells you when a character needs no more. You can keep confirming voices during the extraction: it counts for the sources not extracted yet.

## The queue

![The Extraction tab while a project is being extracted](images/61A-running-en.png)

Each project has its own queue. Press **Extract** and Clipper processes the prepared sources one at a time, only while the project is open. If you open another project, the work stops; it continues when you open this one again.

Each source goes through four stages: **Prepare**, **Classify**, **Clean noise** and **Publish**. The tiles at the top show:

- **SOURCES EXTRACTED**.
- **CLIPS PUBLISHED**, with each character's published clips in a column beside the total.
- **CLIPS TO REVIEW**: the doubtful real clips waiting in the Library.
- **Composed**, when automatic composition is on: the composed lines so far, which arrive doubtful.
- **TIME LEFT**, with the time worked so far beside its label. At first it is an estimate; once this project has extracted about ten minutes of speech, it follows the pace of your own PC. When the queue finishes, the tile becomes **TOTAL TIME**: the time it spent working, without pauses or the time Clipper was closed.

On the source being classified, **Show the model** opens a box with the local model's answers as it writes them, in English; **Hide the model** closes it.

## Pause and cancel

The buttons in the project banner control the queue:

- **Pause** stops at once. **Resume** continues from where it stopped, also after closing Clipper.
- **Cancel** asks first. The sources already finished keep their clips; the one in progress goes back to not extracted, and new sources no longer join by themselves until you press **Extract** again.

## Sources that join later

Once you have pressed **Extract**, sources you add later, or that finish their preparation later, join the queue by themselves and are marked **new**. A watched folder works the same way.

Changes you make afterwards in Voices or in the categories don't extract a source again by themselves. To apply them to a source, use **Extract again** on its row: it replaces that source's doubtful clips and keeps the published ones. A source that fails shows **Retry**.

**Extract again** also looks for lines that had been missed, in sources prepared with version 1.2.0 or earlier: before extracting, Clipper listens again to the stretches left without words. Your answers in Voices are kept. It is done once per source; the ones you add now already have it.

## Where a clip starts and ends

Clipper looks in the sound for where the voice starts and ends, and cuts there: it does not always leave the same margin. When an edge may hold a bit of something else, it listens to the clip again and takes that bit off only when it is very short (under 0.15 seconds) or when it is a word of the phrase beside it. When one of the clip's own words is cut short instead, it makes the clip longer until the whole word is heard. Two voices that sound at once cannot be separated: adjust that edge by hand in [the Library](The-Library).

Sources you already extracted with version 1.2.0 or earlier keep their cut. To give them this one without extracting them again, use **Only cut again** (see [the Library](The-Library)).

## Composed lines

![The Composed lines row after the files](images/155A-composition-en.png)

When automatic composition is on (see [Settings](Settings)), a **Composed lines** row comes after the files. Once the files are extracted, Clipper composes new lines for each character and active category by joining parts they said in one same scene that sound alike, and sends them to the Library as doubtful. The row says **After the files** or **Queued** until then, and **Done** at the end.

- **Composition by character**, under it, shows each character's words, cuttable runs and lines composed so far.
- **Compose again** removes the doubtful lines of automatic composition, for every character or one, and composes new ones.
- **Show the model** shows the lines the local model read, with their score, and why each line was used or left out.

See [The Compositor](The-Compositor) for what composed lines are and how to ask for them yourself. While you ask for lines in the Compositor, or [the assistant](The-assistant) writes a template's draft, the extraction waits paused and continues by itself afterwards.

## Noise reduction

When noise reduction is on, clips with music or noise behind them, hiss or a noisy room included, and phrases you marked as noisy in Voices, are cleaned. After cleaning, the voice is checked again against its character. Special sounds (laughter, screams…) are never cleaned.

When it is off, those clips stay doubtful. Noise reduction is on by default; each project can change it in **Project settings**, and the default is in [Settings](Settings).

## Translation

![A finished extraction](images/61A-finished-en.png)

After a source is extracted, each clip's text is translated with the local model into the interface language (when the source is in another language). This happens afterwards and never stops the extraction. A translation that fails leaves the original text. Qwen 3.5 4B does not translate into every language: [Settings](Settings) says into which ones, and in the others the clips keep their original text.

## Safe clips and doubtful clips

- **Safe clips publish by themselves**: the voice is recognized, the category was confirmed, the edges are clean, the transcription is confident, the clip fits the duration limit, and it has no background noise or was cleaned.
- **Doubtful clips wait** in the Library, with the reason (for example, doubtful voice, the category isn't clear or too long), for you to approve, fix or reject.
- **Special sounds** publish by themselves only when the source was answered as a single voice and the sound is laughter or a scream. Other sounds wait, with the character who speaks right before or after proposed.

When the queue finishes, **View in the Library** takes you to the clips. Only published clips are exported.

Extraction never changes what you already approved, edited or rejected, and a rejected clip never comes back.

## What can go wrong

- **"Some models are missing to extract"**: install them on the **Models** page.
- **"The language model doesn't fit in the graphics card's memory"**: close other applications, such as a game, or choose a smaller model on the **Models** page.
- **"Clipper needs a compatible graphics card to extract"**: this version needs an NVIDIA graphics card. See [Installing](Installing).
- **A character's phrases give no clips**: the character is not recognized yet; give them at least 3 references in [Voices](Voices).

*[Español](Extraccion)*
