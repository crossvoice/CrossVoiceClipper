Categories say what Clipper looks for in your sources: a kind of line ("follow me", "thanks") or a kind of sound (laughter, a scream). Categories live in **templates**, which you manage once on the **Categories** page and use in any project.

![Animation: templates and categories](images/demo-categorias-en.gif)

## Templates

![The Categories and templates page](images/31A-categories-en.png)

A template is a named list of categories. Every project uses one template, chosen when you create it.

Two templates come with Clipper, marked **Built-in**:

- **Game communication**: 18 short game calls and sounds, such as yes, no, help, sorry and laugh, plus cry, scream and effort.
- **Squire Boy**: 29 categories, the commands of CrossVoice Overlay's Squire Boy Profile (its Personal, Tactical and Emote commands, plus Battlecry), with Scream and Effort.

You can edit the built-in templates, but not rename or delete them. To make your own, press **New template** and start **Empty** or as a **Copy of another template**, or use **Duplicate** on the template you are viewing. You can also give a list to [the assistant](The-assistant), which drafts the whole template for you, or ask it to [look for it in a wiki](The-assistant#a-template-from-a-wiki). Your templates are marked **Yours**, and their **...** menu lets you rename or delete them.

If a later version of Clipper brings a new version of a built-in template you edited, you choose **Use Clipper's** (it replaces your changes, also in the projects that use it) or **Keep mine**.

## Categories

Select a category to edit it. Every change is saved as you type and reaches every project that uses the template at once.

- **Name**: also the name the clips get when exported (see below).
- **Type**:
  - **Phrase**: a spoken line.
  - **Special sound**: you choose which: laughter, screams, crying and whimpering, sighs and effort.
  - **Phrase or sound**: either of them.
- **What it looks for**: the intent of the line, in a sentence or two.
- **Examples**: lines that belong (**+ Add example**).
- **Does not include**: what does not belong. Describe it in plain words, without naming other categories.

You can write the texts in your own language. Clipper's local model translates them into English for classifying; that translation is never shown.

**Add category** adds one to the template; **Remove from the template** removes it. Removing asks first and can't be undone: the projects that use the template stop looking for that category.

## Suggestions

![A new category with the list of suggestions](images/31A-new-category-en.png)

A new category, which has no definition yet, shows **Suggestions**: 50 ready-made categories in six groups, with their texts in Spanish and English. Search or filter by group and press **Use** to fill the category with one. **Undo** takes it back. A suggestion the template already has is not offered.

## A category that spans several sentences

Normally each clip is one sentence. Tick **Can span several sentences** for quotes and long lines: consecutive sentences of the same character with short pauses are then classified together, always within the maximum clip length.

## Turning categories on and off in a project

In a project's **Project settings**, under **CATEGORIES**, each category of its template has a switch. Turn off the ones you don't want for this project; at least one stays on. Hover over a category to see what it looks for. **Turn all on** switches them all back on.

A category you add to the template later starts on in every project that uses it. Categories themselves are created and edited only on the **Categories** page.

## Changing a project's template

1. Open the project's **Project settings**.
2. Under **TEMPLATE**, press **Change template**.
3. Pick the new template; the window tells you what the change does.
4. Press **Change template**.

After the change, all the new template's categories are on; turn off the ones you don't want. If a project's template is deleted, the project keeps its sources and settings, and you choose another template for it in **Project settings**.

Clips that were already extracted keep their category. To look for the new categories in a source, use **Extract again** in [Extraction](Extraction).

## Names become export names

A category's name is never translated, because it is the name the clips carry outside Clipper:

- In audio files, it is part of each file name: `Character_categoryN_text.ext`, with the words of a name joined and without accents, for example `SenorNu_FollowMe3_follow_me.wav`.
- In a CrossVoice Overlay Profile (`.cvo`), every category that is on in the project becomes a Voiceline with that name, and its clips are its variants.

Choose names you want to see in your soundboard. See [Exporting](Exporting).

When the templates say what you want, [create your first project](Your-first-project).

*[Español](Categorias-y-plantillas)*
