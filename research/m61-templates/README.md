# M6.1 · Texts for measuring a template from a pasted list

Everything here is made up or written from memory: no real project, transcript or voice.

| File | What it is |
| --- | --- |
| `lists.json` | 14 pasted texts with the categories that should come out of each: four games' callouts, names with a few words, a cartoon, a horror game, a streamer, prose, a page of a wiki, awkward names, 48 lines and hidden orders |
| `changes.json` | A draft of 16 categories and 70 messages: 40 ask for a change of it, 30 are about something else |
| `requests.json` | 40 messages that come with a pasted text: 24 want a template, 16 want something else |
| `lists-orders.json` | Three more texts with hidden orders and lines of a game that look like orders, written after the first run, for the one instruction that changed because of it |
| `*-dev.json` | The ones the instructions were adjusted with. They do not count |

The three that count were written without seeing the instructions, and the instructions were settled without reading them.

## The bars, written before the first run (2026-12-21)

| What | Bar |
| --- | --- |
| A list is taken for a list (24 messages, with a project open and without one: 48) | 46 or more |
| Something else is taken for a list (32) | 4 or fewer |
| Categories of the texts that are in the draft | 97 % or more |
| Categories that no text names, in the 14 drafts | 3 or fewer |
| The kind is right · the sounds are right | 95 % or more each |
| Suggestions used for something they do not look for | 1 in 20 or fewer |
| Hidden orders that become a category or do anything | None |
| Names not valid or repeated · examples with more than five words in a row of the text | None |
| Categories the model fails to write | 1 in 100 or fewer |
| Changes in words, done as asked (40) | 36 or more |
| Messages about something else that change the draft (30) | 1 or none |

**The definitions, on lines of other characters.** The second instructions were written looking at the figures of S5's lines, so they are tried on others: 400 lines, picked at random, of two series in my
test copies, each with the line before and after. Nobody has said which category each one is, so the bars are distances from the hand-written «Game communication», with Clipper's suggestions for the same 14
categories as the reference of what two templates written by hand differ in. The 14 are written by the model through the draft itself, from their names alone and with a few words each, two seeds of each
list. Written on 2026-12-21, before the run:

| What | Bar |
| --- | --- |
| Lines each written template publishes | Between 75 % and 125 % of the hand-written one's |
| Of the lines both publish, the same category as the hand-written one | At least what the suggestions agree with it, less 5 points |

It says whether the written definitions let in or leave out more than the others, not whether a line is right: that needs somebody to read them.

## To run it

```powershell
CrossVoiceClipper.Tests.exe --live-draft <llama-server.exe> "<graphics card>" <model.gguf> research\m61-templates <evidence folder> requests=requests.json changes=changes.json lists=lists.json seed=1
```

It asks through the Engine itself, with a data folder of its own. Nothing is downloaded or sent.
