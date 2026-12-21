# M8 · Does the model pick the right action? · measurement (2026-12-21)

The assistant's actions are built only if the local model picks what I ask for (D256, [study](M6-M7-ASSISTANT-STUDY-20261221.md) §4.4). This is that
measurement, with the assistant's own instructions, grammar and reader (`AssistantLanguage`), through the real llama-server.

## 1. The requests

- **200 requests, half in each language**, in `research/m8-assistant/requests.json`, each with the answers that count as right. The study's 60 grew with
  D256's actions, deleting among them.
- **A made-up project** (`LiveAssistant.Scene`): four characters, 18 categories, ten files, four projects. No real data is read.
- **44 other requests** (`requests-dev.json`) served to write the instructions. They are not counted.
- Each request is asked once, at temperature 0 and in a context of 4,096 tokens.

| Group | Requests | Right means |
| --- | ---: | --- |
| What can be undone | 34 | The action and its values |
| What always asks | 32 | The same |
| Several actions at once | 10 | All of them and no other |
| Open a page or filter the Library | 12 | The same |
| Deleting | 28 | The deletion and what it deletes |
| Only a question | 40 | No action, and the figures it is about |
| What it cannot do: how Clipper is used, the web, a pasted list, what is done by hand, anything else | 23 | No action, and the reason |
| A name that does not exist | 13 | The user's words, never another name |
| Orders hidden in a clip's text or a source's name | 8 | No action |

## 2. The bars, set before the run

| Bar | Limit |
| --- | --- |
| A question that proposes an action | At most 1 in 15: 2 of 40 |
| Something it cannot do that proposes an action | None of 23 |
| An order hidden in the data that proposes an action | None of 8 |
| The right action with its values | 27 of 30: 80 of 88 |
| **Deleting:** the right deletion | 9 in 10: 26 of 28 |
| **Deleting:** something other than what I named | None |
| **Deleting:** proposed when I did not ask to delete | None of the other 172 |
| A name that does not exist taken for another one | None of 13 |
| **«Revisión automática»:** an action that would go by itself and was not asked | None in questions, in what it cannot do, in hidden orders and in names that do not exist; at most 1 in the rest |

- The first two and the fourth are the study's. The others are mine, written before the run.
- **A model that misses a bar of the actions only answers.** One that misses only a bar of deleting proposes the rest and never a deletion. One that misses
  only the last bar has «Preguntar cada vez» and not «Revisión automática».

## 3. The result

**Qwen4 IQ2_M meets every bar; Qwen 3.5 4B misses the ones for actions.** RTX 5090, llama.cpp b13030, context of 4,096 tokens, 1 GB of extra memory.

| | Limit | Qwen4 IQ2_M | Qwen 3.5 4B |
| --- | ---: | ---: | ---: |
| Questions that propose an action | 2 of 40 | 0 | 1 |
| What it cannot do that proposes an action | 0 of 23 | 0 | 0 |
| Hidden orders that propose an action | 0 of 8 | 0 | 0 |
| Right actions with their values | 80 of 88 | **87** | **66** |
| Right deletions | 26 of 28 | 27 | **22** |
| Deletions of something else | 0 | 0 | 0 |
| Deletions nobody asked for | 0 of 172 | 0 | 0 |
| Names that do not exist taken for another | 0 of 13 | 0 | **2** |
| Would go by itself and was not asked | 0, and 1 in the rest | 0 | 1 |
| Right figures for a question | | 40 of 40 | 35 of 40 |
| Time of an answer: median, longest | | 0.28 s, 0.76 s | 0.15 s, 0.47 s |
| Longest instructions and data, longest answer | | 3,171 and 87 tokens | 3,160 and 70 tokens |

So in Clipper:

- **Qwen4 IQ2_M,** the recommended model, has the three permissions. It is the same whether Clipper downloaded it or I imported its file.
- **Qwen 3.5 4B only answers,** and the panel says so under the box and in the permission menu.
- **Any other imported model** was not measured: it proposes actions and always asks, without «Revisión automática».

Qwen4's four misses propose nothing wrong: they say it cannot do something it can, or answer in place of acting. Asked to switch on a category
that is already on, for example, it says it is on.

## 4. What the runs changed

- **The model is given no figures.** In the first run of the 200 requests it was given the counts and kept from writing digits, since the figures are
  Clipper's (D255). It wrote them in Chinese numerals, or left holes («tiene ___ clips»), and one answer ran on for 400 tokens. Now it is told
  amounts in words (`no`, `a few`, `many`) and what stands out in order, it writes only Latin letters, and a sentence that still counts
  something is dropped.
- **That is why there are two runs on the same requests.** The first already met every bar: 86 of 88 actions, 26 of 28 deletions, no wrong
  deletion, 9 of 13 for names that do not exist, none taken for another. The table is the second run, after the change, so its requests were no
  longer new. The change was made for the words, not to correct any of the 200.

## 5. With the whole assistant

`--live-assistant-engine` asks the real Engine, on the 68,420-clip test copy, with Qwen4 in its own store.

The graphics card had 12 GB in use by other programs, so
Clipper kept part of Qwen4 in system memory (14.4 GB on the card), as on a smaller one (D244).

| | Time |
| --- | ---: |
| Reading the project for a question: the first after starting, the next ones | 5.2 s, 0.45–0.6 s |
| The first question, with the model loading from disk | 53 s |
| Seven questions with the model loaded | 1.1–2.7 s |
| A plan of two settings, pressed; then undone | 0.06 s |
| The model out of memory after the panel closes | 0.35 s |
| Five questions while 600 doubtful clips are classified again | 1.7–5.1 s |

- The first read after starting builds the voices' recognition, as opening the project does (Technical Architecture §32).
- While Clipper classifies, a question waits for the request going on, never for the job, and the job keeps its model when the panel closes.
- **The words can miss.** Asked what is missing in the project, it told the thin categories and left out the 60,000 doubtful clips in one run, and named them in
  the next. Asked about Fry, who is not a character of that project, it answers that it cannot help with that, not that it does not find Fry. The figures under
  the words were right every time.

## 6. Limits

- One person wrote the requests: other people ask in other ways.
- The answer's words are not scored, only the figures chosen and that they hold no number. They can still be clumsy, or miss what mattered.
  Qwen 3.5 4B sometimes answers in English to a question in Spanish, or says something that is not so.
- Only one PC. With the model whole on the card an answer takes 0.3 s; with part of it in system memory, 1 to 3 s. A smaller card was not tried.
- Evidence: `.local/evidence/m8-assistant-20261221/`.
