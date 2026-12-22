The assistant is a panel on the right of any page. Ask it how Clipper is used or how your projects are going, or tell it to do something, in your own words. It uses the same language model as the extraction, on your PC: it sends nothing to the internet.

## Opening it

- Click the **Assistant** tab on the right edge, or press **Ctrl + J**. The **×** or the same keys close it.
- Drag its left edge to change its width; Clipper remembers it. A double click on the edge goes back to the usual one. In a narrow window it opens over the page.
- The tag beside its name says what it answers about and acts on: the open project, or **All of Clipper**.
- The conversation goes with you from page to page. **+** starts another one, and none is kept when you close Clipper.

## Asking it

Ask it as in a chat, about how Clipper is used or about your projects:

- “It mixes up two characters, what do I do?”
- “How do I take the clips to Overlay?”
- “What is Mando missing?”
- “Why are there so many doubtful clips?”

It follows the conversation, so you can go on with “and if it won't let me?”. It answers in the language you write in, Spanish or English, even when Clipper is in the other one; it names the buttons as you see them on the screen.

The answer appears while it is written. **Stop** cuts it, and what was already written stays.

The first question can take a while, because it loads the model; the next ones take a few seconds. Meanwhile you see the sections of the guide that fit what you asked. You can ask while Clipper extracts: it waits its turn and the extraction goes on. If the model was loaded only to answer you, it leaves the memory 10 minutes after the last question or when you close the panel.

## Where its answers come from

- **How Clipper is used** comes from this guide, which is inside the program. Under the answer, **In the guide** links the sections it used: select one to read it right there.
- **Clipper counts the figures** at that moment. If the words do not match the card with the figures, trust the card. Its links take you to the page or to the Library, already filtered.
- **The words are the model's**, and it can be wrong. Clipper checks each sentence before showing it: if it names a button that does not exist or a figure nobody counted, it leaves it out and tells you.

If the guide does not explain something, it says so. It does not talk about anything other than Clipper and your projects. With no language model at all, the panel still searches the guide.

The card with the figures and **In the guide** do not come when it looks at your projects itself: see the next section.

## Looking at your projects (a trial)

With **Qwen4-35B-A3B**, when Clipper can give it a context of 32,768 tokens or more (it decides when it loads it, by your graphics card's memory), the assistant looks at your projects itself before it answers, as the same model does in a chat program that gives it tools. It is a trial: it is still wrong more often than it should be.

- It queries the tables of your projects and of Clipper, reads what is said in a file, asks Clipper for its comparison of what is said in the files and searches this guide. All of that only reads; to change something, it shows you its card as always.
- While it looks, the panel says **Looking at your project** and shows each lookup in a row: what it looked at and what it found (“14 rows”, “212 phrases”), how many of the 30 it may make it has used, and one last row while it thinks or checks its answer. **Stop** stops it between two lookups: what it looked at stays, but it does not answer.
- Before it shows you the answer, it checks it against what it looked at, and it can only take words out. That is why the answer comes whole, not while it is written. Clipper's check of each sentence does not apply here: the figures are the ones the model found, and it may add them up or read them wrong. If something matters, look at it on its page.
- Under the answer stays the list of what it looked at.

## Telling it to do things

It can do almost everything you do: switch categories on or off, extract, approve or reject clips, export, add characters, change settings, create projects… Before doing something it shows you a card with what will change.

- **Several things at once** come as a plan, with a mark on each step. Take the mark off what you do not want and press the button once.
- **Clips** are listed on the card with ▶ and their mark. The assistant has not heard them: you listen and decide.
- **Undo** stays beside what can be undone. If you have changed the same thing by hand since, it leaves it alone and tells you.
- **What deletes** is always on its own, on a red card that says what is lost and whether it goes to the Recycle Bin. It always asks.

If you only ask to see something (“show me Mando's doubtful clips”), it opens the page without asking.

## A template from a list

Paste into the box the list of what you want to find in a game or a series, and ask for the template: “make a template from this”. A list, a paragraph or a copied page will do, up to 12,000 characters. A few words for each name help it get them right: `retreat: tells the others to fall back`.

1. Up to 40 categories come out of your text, one in each row. The ones Clipper already has among its suggestions are ready at once; the model writes the others one by one. **Stop** keeps what there is, and the rest can be written later.
2. Press a row to see and change its name, its type and its texts. If it is not what you wanted, say in a few words what it is and press **Write it again**. The yellow triangle marks what is worth a look: two categories that are nearly the same, a sound that does not say which, or a name that did not fit.
3. Untick the ones you do not want. You can also ask for changes in words: “join the two about the ultimate”.
4. Press **Create template**. Until then it is a draft, which touches neither your templates nor your projects. **Discard** throws it away.

The draft is kept: if you close Clipper, it waits for you in the assistant. There is one at a time. While the model writes, the extraction stays paused, and then it goes on by itself.

## A template from a wiki

Ask it for a character's or a game's template: “make me a template with Octane's lines, from Apex Legends”. You do not need to tell it where to look, and you can also give it a page's address. The assistant searches the wikis Clipper may read, reads the whole page that has the lines and drafts the template with the situations in which they are said.

1. With **Ask every time** it asks you once for that template. Press **Search**, or **Don't search** and nothing goes.
2. Then it searches and reads by itself. Each search and each page shows in a list with its wiki, its words or its title and what came back, with one more row while it thinks or writes. **Stop** stops it, and it makes no draft.
3. You get the usual draft, above the list, and you review and create it as one from a list. At its foot it says which pages it comes from, with their wiki and licence. The game's lines are not copied: the examples are written new.

Clipper only reads Wikipedia, in English and Spanish, and the wikis of wiki.gg. Each request carries only the search's words or the page's title, and Clipper's name with its public page; never anything of your projects. It makes at most 30 requests for a template; reading another part of a page it has already read does not count. If the model asks for anything outside those wikis, it does not go, and the list says so.

If a wiki does not let a program read it, as Fandom's do, or says no, it tells you and does not try another way: **Open in the browser** takes you to the page and **Paste the text** leaves the box ready for you to paste it. If no page has the lines, or your internet is off, it also offers **Paste the text**: it does not make the categories up.

## Repeated sources

Ask it "look at my sources and tell me which are repeated" or "do I have any episode twice?". What is repeated is not the model's to decide: it is Clipper's comparison of what is said in each file, the same one you see in **Sources** (see [Your first project](Your-first-project#repeated-sources)). The assistant tells it and shows you a card with the files left over:

- Each file has its mark, what it repeats and how much. Uncheck the ones you want to keep and press **Exclude**.
- The card of a question always waits for you to press it, even with **Automatic review**: you only asked.
- If you tell it to ("exclude the repeated files", or "exclude them" after the list), the same card comes, and with **Automatic review** it goes by itself, since it can be undone; it then says which files it excluded. If you only ask what excluding them would do, it answers and the card waits.
- **Undo** includes them again. Excluding deletes nothing: their clips stay in the Library.
- It also says what it could not compare: the files with nothing transcribed yet. Another dubbing of the same episode is not found, since it says other words.

## What it can do without asking

The button with the hand, under the box where you write, opens **Actions in Clipper**:

| Option | What it does |
| --- | --- |
| **Off** | It only answers |
| **Ask every time** | You confirm each action before it is done. This is the initial option |
| **Automatic review** | What can be undone goes by itself; it asks you about the rest |

If you paste a text with what you ask for, it always asks you, even with **Automatic review**: what that text says was not written by you.

Below, in the same menu, is **Internet, to search wikis**, chosen apart:

| Option | What it does |
| --- | --- |
| **Off** | Nothing leaves your PC: for a template, you paste the text |
| **Ask every time** | It asks you once for each template before it searches. This is the initial option |
| **Automatic review** | It searches without asking, with Clipper's rules, and it ends with the draft: the next template asks again. While it lasts, a blue tag beside the hand button says so |

It also depends on the language model you use:

- **Qwen4-35B-A3B**, the recommended one, has all three options, the internet's too.
- **Qwen 3.5 4B** only answers, and in fewer words: it shows you the figures and the sections of the guide. It is not right often enough to converse or to act. It also writes drafts of templates, but worse, above all in Spanish, and you make the changes yourself in each row.
- **Any other imported model** always asks. With it, and with Qwen 3.5 4B, the internet can only ask.

## What it does not do

- It only searches the internet for a template, and only in the wikis Clipper may read.
- Cutting and joining clips, the cover, duplicating a project or asking the Compositor for lines are done by hand. It tells you and opens the page.

*[Español](El-asistente)*
