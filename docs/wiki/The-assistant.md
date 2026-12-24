The assistant is a panel on the right of any page. Ask it how Clipper is used, what it is made of or how your projects are going, or tell it to do something, in your own words. It uses the same language model as the extraction, on your PC, and it only goes out to the internet to [search wikis and pages](The-assistant#asking-about-the-series-or-the-game), with the permission you choose.

## Opening it

- Click the **Assistant** tab on the right edge, or press **Ctrl + J**. The **×** or the same keys close it.
- Drag its left edge to change its width; Clipper remembers it. A double click on the edge goes back to the usual one. In a narrow window it opens over the page.
- The tag beside its name says what it answers about and acts on: the open project, or **All of Clipper**.
- The conversation goes with you from page to page. **+** starts another one, and none is kept when you close Clipper.
- Until then it remembers the whole conversation, also when you change project: it knows which one each answer was about, and what it does, it does in the one you have open.

## Asking it

![A question about a character, with the figures Clipper counts](images/194A-coverage-en.png)

Ask it as in a chat, about how Clipper is used or about your projects:

- “It mixes up two characters, what do I do?”
- “How do I take the clips to Overlay?”
- “What is Mando missing?”
- “Why are there so many doubtful clips?”

It follows the conversation, so you can go on with “and if it won't let me?” or go back to something from the start of it. In a very long conversation it leaves out the oldest part, sooner if your graphics card has little memory. Qwen 3.5 4B, when it answers you, takes only your last questions into account. With Qwen4-35B-A3B it answers in the language you write in, any of the 30 Clipper has, even when Clipper is in another one; it names the buttons as you see them on the screen. If you ask it for a language (“answer in French”), it keeps to it until you ask for another. In all of them it gets what you ask for right about as often as in Spanish and English.

Qwen 3.5 4B answers only in Spanish and English. If you write to it in another language, or ask it for one, it answers in English and tells you so; the buttons, the cards and the rest of Clipper's own texts stay in the language of your screen. Another model that you import answers in Spanish, in English, in the language you chose for Clipper and in any one you ask it for.

The answer appears while it is written. **Stop** cuts it, and what was already written stays.

The first question can take a while, because it loads the model; the next ones take a few seconds. Meanwhile you see the sections of the guide that fit what you asked. You can ask while Clipper extracts: it waits its turn and the extraction goes on. If the model was loaded only to answer you, it leaves the memory 10 minutes after the last question or when you close the panel.

## Where its answers come from

- **How Clipper is used** comes from this guide, which is inside the program. Under the answer, **In the guide** links the sections it used: select one to read it right there.
- **Clipper counts the figures** at that moment. If the words do not match the card with the figures, trust the card. Its links take you to the page or to the Library, already filtered.
- **The words are the model's**, and it can be wrong. Clipper checks each sentence before showing it: if it names a button that does not exist or a figure nobody counted, it leaves it out and tells you.

If the guide does not explain something, it says so. It does not talk about anything other than Clipper, your projects and the series and games they come from. With no language model at all, the panel still searches the guide.

The card with the figures and **In the guide** do not come when it looks at your projects itself: see the next section.

## Looking at your projects (a trial)

![An answer with the list of what the assistant looked at](images/222-answered-en.png)

With **Qwen4-35B-A3B**, when Clipper can give it a context of 32,768 tokens or more (it decides when it loads it, by your graphics card's memory), the assistant looks at your projects itself before it answers, as the same model does in a chat program that gives it tools. It is a trial: it is still wrong more often than it should be.

- It queries the tables of your projects and of Clipper, reads what is said in a file, asks Clipper for its comparison of what is said in the files and searches this guide. All of that only reads; to change something, it shows you its card as always.
- While it looks, the panel says **Looking at your project** and shows each lookup in a row: what it looked at and what it found (“14 rows”, “212 phrases”), how many it has made, and one last row while it thinks or checks its answer. **Stop** stops it between two lookups: what it looked at stays, but it does not answer.
- Before it shows you the answer, it checks it against what it looked at, and it can only take words out. That is why the answer comes whole, not while it is written. Clipper's check of each sentence does not apply here: the figures are the ones the model found, and it may add them up or read them wrong. If something matters, look at it on its page.
- If an answer speaks of a card or of something done that is not there, Clipper tells the model, so that it prepares it or takes it out. What there is, the cards always say, not its words.
- Under the answer stays the list of what it looked at.
- It looks 30 times at most before it asks you whether to go on: **Go on, 30 more**, or **Answer with what you saw**. The number is changed on the **Models** page, in **The assistant's lookups**, and holds for the internet too, each with its own count. With no limit it stops with **Stop**, or when it looks at nearly the same thing again and again.

## Asking about Clipper itself

With the same model and the same context, it also knows what Clipper is: its version, the programs and models it carries and what each is for, their licenses, which language model you have in use and which graphics card. It does not remember it: it looks at the program you have installed.

- “how does it do it inside?”: every installation carries the code and the documents of its version, and the assistant searches them offline. Under the answer are the files it comes from; each one opens on GitHub at the lines it read. See [How it works inside](How-it-works-inside).
- “is there a newer version?”, “does anyone else have this problem?”: it looks at Clipper's page on GitHub, with the internet permission you choose. No word of yours goes out.

## Asking about the series or the game

It also answers about the series, games, characters, actors, episodes and dubbings of your projects: “does the same actor play Data and Lore?”. It looks it up on the internet, with the permission you choose, in the wikis a program may read, Wikipedia among them.

- Each fact has beside it the page it comes from. Clipper checks that its words are there, and if they are not it does not show it. What it does not find it says, and does not fill in from memory.
- When the fact explains something of your project, it tells you: one actor who voices two characters leaves more doubtful phrases between them.
- Nothing of your project goes out. If you ask “who plays each character of this project?”, it says which names you would have to write yourself, with an example question.

## Asking with images (a trial)

![A question with three numbered images and its answer](images/251-answered-en.png)

You can paste a screenshot in the box (Ctrl + V, for example after Windows + Shift + S), drop images on the panel or choose them with the image button, and ask about them: about a screen of Clipper, a notice, or something of your projects they show. It is a trial: it sometimes misreads a small detail, or says of one image something that is in another.

- Up to **10** go with one question, each with its number, and the answer names them by it (“the second image”). With the model shared between the graphics card and system memory, **4** go. PNG or JPG, up to 16 MB and 8192 pixels a side. A question carries images or a pasted text, not both: the last one you paste takes the other's place, and you can bring it back.
- Only **Qwen4-35B-A3B** reads images, with its image reader, which is downloaded with the model (0.9 GB of its 27.5). If you already had the model, Clipper only downloads the reader, and the model keeps working meanwhile. The first image after the model loads takes a few seconds longer, since Clipper starts it again with the reader; then it stays ready until the model's memory is released.
- The model sees each image whole and zooms in on a part to read what is small. Meanwhile the panel says **Looking at the images** and shows each zoom and each search of this guide.
- Only the model on your PC reads the images: they do not go to the internet, to the searches in the wikis or to the diagnostics, and they are not saved on disk. They are forgotten with **+** or when Clipper closes.
- If you ask it to do something with images, it shows you its card and always asks, in **Automatic review** too. If you ask it to search a wiki, it answers with what the images show: to search, ask without them.
- A click on an image of your question opens it larger; ← and → go from one to another.

## Telling it to do things

![A plan with a mark on each step, before anything changes](images/196B-plan-en.png)

It can do almost everything you do: switch categories on or off and write what goes in each, extract, approve, reject or delete clips, export, create or change an export profile, add characters, change settings or the library folder, create, duplicate or delete projects… Before doing something it shows you a card with what will change.

- **Several things at once** come as a plan, with a mark on each step. Take the mark off what you do not want and press the button once.
- **Clips** are listed on the card with ▶ and their mark. The assistant has not heard them: you listen and decide.
- **Undo** stays beside what can be undone. If you have changed the same thing by hand since, it leaves it alone and tells you.
- **What deletes** is always on its own, on a red card that says what is lost and whether it goes to the Recycle Bin. It always asks.
- A category's definition comes written on the card, in boxes you can correct before saving it. If you ask for a category Clipper does not have among its suggestions, the card brings its text too.
- A line from the Compositor (“have Nora say she is going to sleep”) is prepared at once and shown with ▶ and its score. You tick the ones you want and they go to the Library.
- Deleting clips takes two steps, as by hand: first it rejects them, and the rejected ones it deletes on another card.

Duplicating, changing the text of a category that already exists, the profiles, the library folder and the Compositor's lines need **Qwen4-35B-A3B** with a context of 32,768 tokens, as looking at your projects does.

If you only ask to see something (“show me Mando's doubtful clips”), it opens the page without asking.

## A template from a list

![The draft of a template with one of its categories open](images/208A-row-en.png)

Paste into the box the list of what you want to find in a game or a series, and ask for the template: “make a template from this”. A list, a paragraph or a copied page will do, up to 12,000 characters. A few words for each name help it get them right: `retreat: tells the others to fall back`.

1. Up to 40 categories come out of your text, one in each row. The ones Clipper already has among its suggestions are ready at once; the model writes the others one by one. **Stop** keeps what there is, and the rest can be written later.
2. Press a row to see and change its name, its type and its texts. If it is not what you wanted, say in a few words what it is and press **Write it again**. The yellow triangle marks what is worth a look: two categories that are nearly the same, a sound that does not say which, or a name that did not fit.
3. Untick the ones you do not want. You can also ask for changes in words: “join the two about the ultimate”.
4. Press **Create template**. Until then it is a draft, which touches neither your templates nor your projects. **Discard** throws it away.

The draft is kept: if you close Clipper, it waits for you in the assistant. There is one at a time. While the model writes, the extraction stays paused, and then it goes on by itself.

## A template from a wiki

![The assistant asks before it searches the wikis](images/221-asks-en.png)

Ask it for a character's or a game's template: «make me a template with Octane's lines, from Apex Legends». You don't need to tell it where to look, and you can also give it a page's address. The assistant searches the wikis first: it looks up the game's wikis on Wikidata, reads the page with the lines whole and writes the draft with the situations they are said in.

1. With **Ask every time** it asks you once before it searches. Select **Search**, or **Don't search** and nothing goes out.
2. Then it searches and reads by itself. Each request is listed with a mark of where it went (**Wiki**, **Steam** or **Web**), its words or title and what came back, with one more row while it thinks or writes. **Stop** ends it, with no draft.
3. The usual draft appears, above the list, and you review and create it as one from a list. Its foot says which pages it comes from, with their site and licence. The game's lines are not copied: the examples are written anew.

You don't need to say again which game you mean: to search, it reads what you wrote in the conversation and what its earlier searches found. If that doesn't tell it which game or character it is, it asks you before it searches, and goes on when you tell it, without asking for permission again.

If the wikis don't have the lines, the list stops on a question: **Search other pages** searches Steam's guides for the game and the pages the wikis name, and **No, I'll paste the text** ends there. It always asks, in **Automatic review** too.

It reads any wiki, one it doesn't know too, when its rules let a program read it, and it checks any other page's robots.txt first. It never reads Fandom, Reddit or 101soundboards, whose rules don't allow it, nor a search engine's pages. It needs no keys or accounts, and costs nothing. Each request carries only the search's words, which it takes from your messages in that conversation and from the pages it reads, the page's title or address, and Clipper's name with its public page. It carries nothing of your projects, except what you write yourself: when it searches, it does not read what it told you about them, nor a text you pasted.

It looks 30 times at most before it asks whether to go on: **Go on, 30 more**, or **Write with what you read**. That number is changed on the **Models** page, in **The assistant's lookups**: 30, 50, 100, 200 or **No limit**. With no limit it never repeats a search and stops when it searches nearly the same thing again and again; **Stop** always ends it. Reading another part of a page it has already read does not count.

If a page does not let a program read it, or says no, it tells you and does not try another way: **Open in the browser** takes you to it and **Paste the text** leaves the box ready for you to paste it. If the lines are on a wiki Clipper cannot read, it tells you which one, and **Open in the browser** takes you to its search. If it finds them nowhere, **Search in the browser** opens your browser with the search written, for you to choose the page. With your internet off it offers **Paste the text**. It does not make the categories up.

You can also ask it what the wikis have: «which games have voice lines we can use?». It answers with what it found, with links to its pages, and offers to make the template of one.

## Repeated sources

![The card with the repeated files left over](images/215A-card-en.png)

Ask it "look at my sources and tell me which are repeated" or "do I have any episode twice?". What is repeated is not the model's to decide: it is Clipper's comparison of what is said in each file, the same one you see in **Sources** (see [Your first project](Your-first-project#repeated-sources)). The assistant tells it and shows you a card with the files left over:

- Each file has its mark, what it repeats and how much. Uncheck the ones you want to keep and press **Exclude**.
- The card of a question always waits for you to press it, even with **Automatic review**: you only asked.
- If you tell it to ("exclude the repeated files", or "exclude them" after the list), the same card comes, and with **Automatic review** it goes by itself, since it can be undone; it then says which files it excluded. If you only ask what excluding them would do, it answers and the card waits.
- **Undo** includes them again. Excluding deletes nothing: their clips stay in the Library.
- It also says what it could not compare: the files with nothing transcribed yet. Another dubbing of the same episode is not found, since it says other words.

## Removing or excluding files

![The red card that removes files, with the clips each one loses](images/298-remove-en.png)

Ask it to remove one or more files of your sources from the project, by name or by a rule: "delete the sources that start with TMP, with their clips", "remove the ones that end with 720p", "exclude the ones with trailer in their name". With **Qwen4-35B-A3B** and a context of 32,768 tokens, anything that tells them apart will do: "the ones shorter than 6 minutes", "the ones that gave no clip", "the ones in the Interviews folder that are in English". Clipper looks for the files in every source of the project; the model only writes the rule.

- **Remove** deletes their audio copy, their phrases and their clips, published ones too, and can't be undone. A red card always comes and waits for you to press it, in **Automatic review** too. Your original files are not touched, and a removed file does not come in again while it is still in the watched folder.
- The card says how many clips are lost and how many of them are published, and how many assigned voice samples, in all and for each file; when you uncheck one, the total goes down. It also says which folder each one is in when there could be a doubt. Uncheck the ones you want to keep and press **Remove**.
- It also says whether the same thing stays in another file of the project, and in which one, or whether there is no other copy and it is lost with its clips. If it could not be compared, because it is not transcribed yet or hardly anything is said in it, or if others are still to be transcribed, it says that it is not known.
- **Exclude** deletes nothing: their phrases and clips stay, and it can be undone. Its card also waits for you to press it, in **Automatic review** too, so that you see which files it takes. To count on them again, ask it to include them again or press **Undo**.
- If you say which ones stay ("keep only the ones with Faro and delete the rest"), it takes all the others, and never one that has it. If it isn't sure which ones you want to keep, it touches none and asks you what their names have.
- After a question about some files ("which ones end with TMP?", "how many are shorter than 6 minutes?"), "exclude them" or "delete them" is about those same files.
- The ones that start with some words are not the ones that end with them. The end is looked at without the extension, unless you say it ("the ones that end with .mp4"). If the rule starts or ends with a sign, such as `[TMP]`, it only takes the names that have it just so.
- If no file fits the rule, it tells you and does not remove others in their place. If you only ask what removing them would do, it answers and removes nothing.

By hand it is done in **Sources**, file by file or with the ones you tick: see [Your first project](Your-first-project#files-that-leave-a-watched-folder).

## What it can do without asking

![The menu with the permissions of the assistant](images/198-permission-en.png)

The button with the hand, under the box where you write, opens **Actions in Clipper**:

| Option | What it does |
| --- | --- |
| **Off** | It only answers |
| **Ask every time** | You confirm each action before it is done. This is the initial option |
| **Automatic review** | What can be undone goes by itself, except excluding files or including them again by their names; it asks you about the rest |

If you paste a text with what you ask for, it always asks you, even with **Automatic review**: what that text says was not written by you. The same goes for the first questions after you change project in the same conversation: the card shows you what it would do, in the one you have open. It also asks you first when you write in French, Dutch, Polish, Czech, Slovak, Finnish, Greek, Arabic or Thai: in those languages it does something other than what you asked for more often than in Spanish, or, when the category you name does not exist, it takes another one for it.

Below, in the same menu, is **Internet, to search wikis and pages**, chosen apart:

| Option | What it does |
| --- | --- |
| **Off** | Nothing leaves your PC: for a template, you paste the text, and questions about the series go unanswered |
| **Ask every time** | It asks you once before it searches. This is the initial option |
| **Automatic review** | It searches without asking, with Clipper's rules, and it ends with the draft, or when it asks you which game you mean: the next template asks again. Before going beyond the wikis, or past the limit of lookups, it asks all the same. While it lasts, a blue tag beside the hand button says so |

It also depends on the language model you use:

- **Qwen4-35B-A3B**, the recommended one, has all three options, the internet's too.
- **Qwen 3.5 4B** only answers, and in fewer words: it shows you the figures and the sections of the guide. It is not right often enough to converse or to act. It also writes drafts of templates, but worse, above all in Spanish, and you make the changes yourself in each row.
- **Any other imported model** always asks. With it, and with Qwen 3.5 4B, the internet can only ask.

## What it does not do

- It only searches the internet for a template, a question about the series or the game, or Clipper's page on GitHub, and only where each site's rules let a program read. It never reads a search engine's pages.
- Cutting and joining clips and the cover are done by hand: they have to be heard or seen. It tells you and opens the page.
- It gives no recipes, no weather, nor anything that has nothing to do with Clipper and your projects.

*[Español](El-asistente)*
