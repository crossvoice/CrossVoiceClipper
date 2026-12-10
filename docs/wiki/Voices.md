In the **Voices** tab you tell Clipper who speaks in your sources. Clipper never decides a voice by itself: only what you confirm is used to recognize a character, and a phrase nobody recognizes gives no clip.

![Animation: confirming voices](images/demo-voces-en.gif)

The left panel lists what is waiting for you under **TO CONFIRM** and your **CHARACTERS** with their state.

## A source with a single voice

![The single-voice question for a source](images/52A-una-voz-en.png)

When the whole audio of a source seems to be one voice (a voice pack, a compilation of one character), Clipper asks one question instead of making you confirm samples:

1. Listen to the samples it shows.
2. Under **Whose is all the audio of this source?**, write the character's name (or pick an existing one).
3. Press **Yes, it's all…**. The whole source now belongs to that character, with no references needed.

If you hear more than one voice, press **No, there are more voices** and assign samples instead. You can change the answer whenever you want with **Change the answer**.

The answer covers that source only. To recognize the same character in other sources, give them references too (see below).

## Several voices: samples per character

![Samples to assign, with one answer per phrase](images/51A-muestras-en.png)

**Samples to assign** shows varied phrases from the prepared sources. For each one:

1. Press play and listen.
2. Under **Who is speaking?**, pick the character, or:
   - **+ Another character** to create a new one with that phrase;
   - **Not on the list** for a voice you don't want;
   - **Several voices or unclear** when you can't tell.
3. Click the same answer again to clear it.

Each phrase you confirm becomes a **reference** for that character. A character is recognized from **3 references**; 5 or more varied ones work better. Until then, its phrases are not recognized or extracted as theirs. **10 more** brings more samples when there are any.

Confirmed voices are recognized in every source of the project, including sources you add later. Voices are not shared between projects.

## Adding a character

Press **Add character** and write the **Character's name**. The name is used in the exported file names (for example `Mando_hello1_…`), so it can't repeat in the project and it can't contain characters a file name can't hold.

To rename or remove a character, use the **...** button on its page. **Remove character…** stops using its references and returns those samples to **Samples to assign**; no audio is deleted.

## Suggestions to confirm or reject

![A character's page with its suggestions and the learning meter](images/51-personaje-en.png)

Once a character is recognized, its page keeps suggesting phrases that may be theirs, the doubtful ones first. Answer each one:

- **It's *name***: it is theirs and becomes a reference.
- **It's *name*, noisy**: it is theirs, but heard under heavy noise or music (see below).
- **Unclear**: you can't tell.
- **No**: it isn't theirs; it now counts as **Not on the list**.

Each answer has **Undo**. Every answer teaches Clipper, so a few minutes here mean more clips that publish by themselves later.

## Strictness and the meter

The strictness decides how closely a phrase must resemble a character to count as theirs. Stricter means fewer phrases of another person, but more of the character's own slip through.

- By default the strictness is **automatic**: it adjusts itself from your answers.
- **Set it by hand** fixes it yourself; **Back to automatic** returns it to automatic. The starting point for new voices is in [Settings](Settings).
- The box **With this strictness, in the whole project** shows how many phrases would be the character's, and how many doubtful ones would go to review.

At the bottom of the page, **How well Clipper has learned *name*** shows a bar from **Learning** to **Learned**: how little your last answers still change what is recognized. When it barely moves, the voice is ready. The meter starts once the character is recognized, and its percentage also shows in the left panel.

## Marking noisy phrases

Use **It's *name*, noisy** for a phrase that is clearly the character but has loud music, effects or other noise behind it. It stays theirs, but it doesn't teach their voice, so it never makes recognition worse. When noise reduction is on, these phrases are cleaned at extraction (see [Extraction](Extraction)).

## What can go wrong

- **A character says "Needs more samples"**: confirm more phrases for them in **Samples to assign** until they have 3 references.
- **The wrong person is recognized**: answer **No** to their suggestions, or set a stricter value by hand.
- **Too few phrases are recognized**: confirm more varied references (different moods, loud and quiet lines).

*[Español](Voces)*
