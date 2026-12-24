In the **Voices** tab you tell Clipper who speaks in your sources. Clipper never decides a voice by itself: only what you confirm is used to recognize a character, and a phrase nobody recognizes gives no clip.

![Animation: confirming voices](images/demo-voces-en.gif)

The left panel lists your **CHARACTERS** with their state and, below them, what is waiting for you under **TO CONFIRM**.

## A source with a single voice

![The single-voice question for a source](images/52A-question-en.png)

When the whole audio of a source seems to be one voice (a voice pack, a compilation of one character), Clipper asks one question instead of making you confirm samples:

1. Listen to the samples it shows.
2. Under **Whose is all the audio of this source?**, write the character's name (or pick an existing one).
3. Press **Yes, it's all…**. The whole source now belongs to that character, with no references needed.

If you hear more than one voice, press **No, there are more voices** and assign samples instead. You can change the answer whenever you want with **Change the answer**.

The answer covers that source only. To recognize the same character in other sources, give them references too (see below).

## Several voices: samples per character

![One sample at a time, with the moment's video and its other phrases](images/165B2-sample-en.png)

**Samples to assign** shows varied phrases from the prepared sources, one at a time («Samples to assign · 1 of 16»):

- **On the left, the moment's video**: from 3 s before the phrase to 3 s after, cut from your original file. **Play** plays it (if it is still being prepared, one press is enough: it starts as soon as it is ready), **Repeat the sample** plays the phrase again, and **Open in my player** opens the original file in your system's player (look for the time shown under the video). For a source with no video, its audio plays.
- **On the right, This moment** lists every phrase of those seconds in order. The sample is the highlighted row, with large answers. The other phrases have the same answers, so when the sample turns out to be someone else, you can still mark the character you are looking for in a phrase next to it. ▶ on a phrase shows it in the video.

To answer a phrase:

1. Listen to it.
2. Under **Who is speaking?**, pick the character, or:
   - **+ Another character** to create a new one with that phrase;
   - **Not on the list** for a voice you don't want (it helps too: Clipper learns not to mix it up);
   - **Several voices or unclear** when you can't tell.
3. Click the same answer again to clear it. The number keys answer the sample.

Answering never changes the card. **Confirm and next** (or Enter) moves to the next sample, and its video is prepared. **Skip** and **Previous** move without answering, and **Undo** reverses your last answer.

The samples come in an order that learns from your answers: first, the voices your answers don't know yet; then those that sound like phrases you already answered, of a character already recognized or ones you marked **Not on the list**. Two samples of the same voice never come in a row while another can come between. That way you find the characters you are missing sooner.

Each phrase you confirm becomes a **reference** for that character. A character is recognized from **3 references**; 5 or more varied ones work better. Until then, its phrases are not recognized or extracted as theirs.

Confirmed voices are recognized in every source of the project, including sources you add later. Voices are not shared between projects.

## A voice you keep turning down

![A voice turned down several times, offered as a new character](images/225A2-new-voice-en.png)

When you answer **Not on the list**, or **No** on a character's suggestions, at least three times and in two files or more to phrases that sound like the same voice, Clipper offers it once under **TO CONFIRM** as **A voice you keep turning down**. It is often a character you haven't created yet, or the same actor voicing another character.

1. Listen to its phrases: ▶ on one shows it in the moment's video, as with the samples.
2. If it is a character you want, type its name in **Character's name** and press **Create the character with these 7 phrases**: those phrases become its references and the character is recognized at once. With the name of a character that already exists, its phrases are added to that character.
3. If you don't want it, press **Not interested**: its phrases stay **Not on the list** and it is not offered again unless you say **No** to it three more times.

After you create the character, **Undo** puts its phrases back as they were.

## Adding a character

Press **Add character** and write the **Character's name**. The name is used in the exported file names (for example `Mando_hello1_…`), so it can't repeat in the project and it can't contain characters a file name can't hold.

As soon as you create it, Clipper starts looking for it where the others say the name (see the next section).

To rename or remove a character, use the **...** button on its page. **Remove character…** stops using its references and returns those samples to **Samples to assign**; no audio is deleted.

## Finding a character by name

![A suggestion from near the place where the name is said](images/261A-name-search-en.png)

Whoever is called usually answers. So, while a character has fewer than 3 references, its page looks for the voice near the places where somebody says the name, in every prepared source. The left panel says **Looking where their name is said**.

- The suggestions come one at a time, like the others: first, the voice that comes back most near the name. Under each one you see where it comes from («Voice repeated in 4 files»), and in **This moment** the phrase that says the name is marked **their name is said here**. Answer them the same way: with 3 that are theirs, Clipper recognizes the voice.
- **Look where their name is said**, at the top, is on at first and **turns itself off** once the voice is recognized, because from then on the suggestions come from it. You can turn it on or off by hand whenever you like, for each character. If you turn it off by hand before the 3 references, it stays off.
- Beside it you see which name is looked for: the character's without its title (for *Mr. Zorn*, *Zorn*). If hardly anyone says it as you wrote it, Clipper looks for the one written almost the same that is said much more. With **Change** you set others, up to 5: a nickname, a surname, or the way the transcript writes it. If you leave none, it goes back to its own.
- If nobody says the name, the page tells you: try a nickname or a surname, or press **See the samples** to look for the character in **Samples to assign**.

In languages where a name changes its ending with the sentence, add the other forms too with **Change**.

## Suggestions to confirm or reject

![A character's page with a suggestion and how settled its recognition is](images/51-character-en.png)

Once a character is recognized, its page keeps suggesting phrases that may be theirs, the doubtful ones first. They come one at a time, like the samples («Suggestions for *name* · 1 of N»), with the moment's video and the moment's other phrases. On all of them, the page's character comes first under **Who is speaking?**. Answer each one:

- **It's *name***: it is theirs and becomes a reference.
- **It's *name*, noisy**: it is theirs, but heard under heavy noise or music (see below).
- **Unclear**: you can't tell.
- **No**: it isn't theirs.

Then press **Confirm and next**. **Undo** reverses your last answer. Every answer teaches Clipper, so a few minutes here mean more clips that publish by themselves later.

When you answer **No** to a suggestion, the phrases that sound the same are no longer suggested to that character, so it doesn't propose the same voice again and again (it happens when one actor voices several characters).

## Strictness and the meter

The strictness decides how closely a phrase must resemble a character to count as theirs. Stricter means fewer phrases of another person, but it misses more of the character's own.

- By default the strictness is **automatic**: it adjusts itself from your answers.
- **Set it by hand** fixes it yourself; **Back to automatic** returns it to automatic. The starting point for new voices is in [Settings](Settings).
- The box **With this strictness, in the whole project** shows how many phrases would be the character's, and how many doubtful ones would go to review.

At the bottom of the page, **How settled *name*'s recognition is** shows a bar from **Learning** to **Settled**: how little your last answers still change what is recognized. It doesn't tell whether the references are right, so it is worth listening again to any that seem out of place. When it barely moves, the voice is ready. Beside it, Clipper says how much of what sounds like the character it already decides by itself. The meter starts once the character is recognized, and its percentage also shows in the left panel.

## Marking noisy phrases

Use **It's *name*, noisy** for a phrase that is clearly the character but has loud music, effects or other noise behind it. It stays theirs, but it doesn't teach their voice, so it never makes recognition worse. When noise reduction is on, these phrases are cleaned at extraction (see [Extraction](Extraction)).

## In a narrow or vertical window

In a window taller than wide, the characters go on top, several to a row, and the samples below; drag the line between them to give the list more height, and Clipper remembers it. In **Layout**, at the end of the row of tabs, you can choose **Side by side** or **One above the other**, and **The samples first**. In a low window, the whole project page scrolls so the samples have room.

## What can go wrong

- **You can't find a character**: create it and open its page, which looks for it where the name is said (see the section on finding a character by name, above).
- **A character says "Needs more samples"**: confirm more phrases for them in **Samples to assign** until they have 3 references.
- **The wrong person is recognized**: answer **No** to their suggestions, or set a stricter value by hand.
- **Too few phrases are recognized**: confirm more varied references (different moods, loud and quiet lines).
- **You are missing a character who sounds like one you have**: their phrases come last among the samples and show in the other character's suggestions. Answer **No** to them there; after three, Clipper offers the voice under **TO CONFIRM** so you can name it.

*[Español](Voces)*
