# Overlay's languages in Clipper · audit (2026-12-22)

Clipper's interface, its user's guide and its assistant work in Spanish and English (D10, D206, D262). CrossVoice Overlay ships its interface
in 30 languages. I want Clipper to support the same ones, the language the assistant answers in included. This audit lists what in Clipper is
bound to its two languages, what each of Overlay's languages needs, how translations would be made, checked and disclosed, what the guide and
the assistant need, what each part costs, and how I would split it. Nothing is built; Overlay's repository was only read (D51).

## 1. The short answer

- **The interface is ready for more catalogs, not for more languages.** Every text has a stable key (D10), but the language is a two-value
  setting (`Languages.Supported`), plurals have two forms, the culture is Spain's or the United States', the fonts cover 23 of the 30
  languages, nothing runs right to left, and dozens of places choose between Spanish and English by hand (§3).
- **The catalogs are larger than Overlay's:** 3,079 keys and about 18,300 English words, against Overlay's 2,712 keys. They carry no
  translator context; Overlay's carry one for every key (§5).
- **Overlay's method can be followed as it is** (§2): the English source with a context, a record per entry with the hashes of the source
  and of the translation, an honest status (`needs-review`, `ai-reviewed`, `context-reviewed`, `native-reviewed`), a catalog check that fails
  on missing, stale or broken entries, and a runtime that falls back to English per key and counts it. None of Overlay's 29 catalogs has
  had a native review; that is disclosed, not hidden.
- **The extraction is mostly language-free.** Transcription already covers about 100 languages and classification is in English (D101).
  What follows the interface is each clip's translation (D32) and the categories' shown texts (§3.6).
- **Some of it would go wrong quietly with a third language** (§3): the clips' translation names only «Spanish» or «English», so every
  new language would get English; Whisper's `pt` or `zh` never equals `pt-BR` or `zh-Hans`, so those clips would be translated into
  their own language; a category without the interface's text shows the Spanish one; the CSV keeps Spanish's separator for Spanish
  only; a date in Arabic or Thai would come out in another calendar; and exported file names drop every letter outside ASCII.
- **The assistant is the hard part** (§7). Its language detection, its «answer in» line, Clipper's words, the sentence check, the guide
  search and the template draft are all written for Spanish and English, and some of it fails silently in other scripts: the sentence
  check drops a sentence with any letter above U+024F that neither the question nor what the model was given holds, so with the guide
  in English most sentences of a Greek, Russian, Arabic, Hindi, Thai, Japanese, Chinese, Korean or even Vietnamese answer would be
  dropped. Changing Clipper's language by asking is a value of M8's grammar, so more languages there change M8's first request and need
  M8's measurement again with both models.
- **Neither model has been measured outside Spanish and English.** M8 can be measured in every language automatically (its right
  answers do not depend on the language); a conversation (M7.1) needs someone who reads the language.
- **The guide** (15 pages, about 17,200 English words) is the largest text after the catalogs, and D264 makes every later change update
  it in every language. I would keep it in Spanish and English and let the assistant answer from it in any language (§6).
- **Proposed split** (§9): I1 the foundation with one pilot language; I2 the interface in the other languages written left to right; I3
  right to left for Arabic; I4 the assistant and the clips' translations in other languages, after the whole assistant's candidate
  (D263); I5, optional, the guide in a first group of languages.

## 2. How Overlay does it (read in place, nothing changed)

### 2.1 The roster and the runtime

- **`Catalogs/languages.json`** lists the 30 languages with their code, native name, flag and plural categories: en, es, fr, de, it,
  pt-BR, pt-PT, nl, pl, cs, sk, hu, ro, sv, da, nb-NO, fi, el, uk, ja, ko, zh-Hans, zh-Hant, hi, th, vi, id, tr, ar, ru.
- **`LanguageCatalog.Resolve`**: an explicit choice first; the automatic choice follows Windows' preferred UI languages in order
  (`GetUserPreferredUILanguages`); regional and script matching (`zh-TW`, `zh-HK` and `zh-MO` are Traditional, any `pt` but Brazil's is
  Portugal's, `no` and `nb` are Norwegian Bokmål); English last. A saved value Overlay does not know is kept and shown as English.
- **`LocalizationService`**: presentation only, it never changes the thread's culture, serialization or input. Each text is read in the
  chosen language and compared with the English placeholders (`CompatibleFormat`); a missing or broken translation falls back to the
  English and is counted in its diagnostics (`L10N:invalid-translation:<code>:<key>`). `Count` picks the CLDR plural category per language
  (zero, one, two, few, many, other: Arabic uses all six, Polish, Russian and Ukrainian four, Japanese, Korean, Chinese, Thai, Vietnamese
  and Indonesian one).
- **WPF**: `Loc.BindLanguage` binds each window's `Language` to the culture (so WPF's composite font picks Japanese or Chinese glyphs for
  the same characters) and its `FlowDirection` to the culture's direction. `DirectionalText` isolates names and keys inside a right-to-left
  sentence (FSI and LRI marks turned into left-to-right spans).
- **No fonts are bundled in the Desktop**: Windows' own fonts draw every script. The language selector is a searchable list with a flag
  and the native name (`LanguageSelector.xaml`); the 30 flags come from Flagpedia with a `SOURCES.json` of hashes, the same images
  Clipper's two flags already are.

### 2.2 How translations are made, checked and recorded

From `tools/crossvoice-localization/README.md` and the catalogs:

- **The English `Strings.resx` is the source; every key has a translator context.** The source hash covers the English and its context,
  so changing either makes every translation of it stale.
- **`translation-state.json`** keeps, per language and key, the source hash, the translation's own hash (so a later hand edit is noticed),
  the status and who made it and how it was checked. Statuses: `needs-review` (unchecked draft, never shipped as complete), `ai-reviewed`
  (written and checked for meaning by a language model), `context-reviewed` (a second, separate read of critical texts: warnings,
  limits, permissions, privacy, actual button captions), `native-reviewed` (never inferred). `sameAsEnglishReason` is required for a
  value left in English (a key cap such as «Enter»).
- **Today:** 104,809 entries over 29 languages, 95,161 `ai-reviewed` and 9,648 `context-reviewed`, none native. About 13,400 entries were
  drafted by a local model through LM Studio and reviewed; that way was stopped part way and the rest written directly.
- **The tools** (`catalog.py export-work | apply | validate`, `batches.py`, `coverage.py`, `ui_gate.py`, `CompiledCatalogs`):
  export only missing or stale entries with their hashes, glossary and constraints; apply a whole response only after checking it;
  validate fails on missing, stale, obsolete, invalid or undisclosed English values; a literal gate fails a build that adds text outside
  the catalogs; the compiled resources of a candidate are compared with the source. The check reads placeholders, plural forms
  per language, protected names (`CrossVoice`), binary units (`GiB` stays `GiB`), mnemonics and length limits from `constraints.json`,
  and four numeric hints with each culture's decimal separator.
- **`glossary.json`** explains Overlay's own words (Profile, Page, Voiceline, Variant…) for the translator, and `preferred-terms.json`
  holds each language's chosen term.
- **The website** (`web/crossvoice/i18n`, 345 keys) is in the same 30 languages, written with term sheets taken from the app's catalogs
  so product words match, with a register per language (tú, du, vous, вы, polite Japanese…), all `ai-reviewed`. It bundles Manrope for
  Latin, Greek, Cyrillic and Vietnamese and names Windows' fonts per language for the rest (`:lang(ja)` Yu Gothic UI, `zh-Hans` Microsoft
  YaHei UI, `zh-Hant` Microsoft JhengHei UI, `ko` Malgun Gothic, `th` Leelawadee UI, `hi` Nirmala UI, `ar` Segoe UI).
- **The rule for later work:** any change to public text keeps all the catalogs in the same change, and unchanged texts are never
  translated again.

What Clipper can take as it is: the roster file, the resolver, the plural table, the statuses and the record per entry, the
catalog check's rules, the flags, the per-language font stacks, and Overlay's own translations of the words both products share (Profile,
page, Voiceline, `.cvo`, Overlay's page names) as a term sheet. What it cannot take: the code itself (D51); Clipper copies it.

## 3. What in Clipper is bound to Spanish and English

Paths are under `src/` unless they start with `tools/` or `tests/`. The assistant is in §7 and the guide in §6.

### 3.1 The setting, the selector and the build

- **The setting** `language` is `es` or `en`: `Languages.Supported` and `IsSupported` (`Engine/Contracts/Codes.cs`), checked in
  `ClipperEngine.cs` and kept for the installer by `InstalledCopy` (`es` or `en` only); `SavedLanguage.Read` for the launcher and the
  Linux scripts; the web's `Language = 'en' | 'es'` (`i18n.ts`, the generated `contracts.ts`).
- **The first start** takes Windows' language when it is Spanish and English otherwise (`Loc.WindowsLanguage`), and the browser's the
  same way (`browserLanguage`); with 30 it becomes Overlay's resolver over the preferred languages in order.
- **The selector** in Ajustes and in the first start, in both clients, is a plain list of two with a flag and the native name
  (`PageViewModels.cs`, `Theme/Controls.xaml`, `Settings.tsx`, `FirstStart.tsx`). Thirty need a search and a scroll, as Overlay's
  `LanguageSelector`; a new screen, so mockups first (D52).
- **The build** embeds each `.resx` by name (`Desktop.csproj`), the two catalogs into the Engine as `strings.es.xml` and `strings.en.xml`
  (`Engine.csproj`, read by `ScreenNames`) and the two web catalogs into the Host (`Host.csproj`); `Build-Release.ps1` and
  `Build-Candidate.ps1` require the `es` satellite folder, and the installer deletes it by name on update.
- **Catalog texts that name the two languages**, such as the error help «Elige español o inglés» and the setting's own text, are
  written again.

### 3.2 The catalogs, their tools and their tests

- **The Desktop's** `Strings.resx` and `Strings.es.resx`, 3,079 keys each, about 18,300 English words and 104,500 characters; the largest
  areas are the assistant (696 keys), errors (303), the Library (221), sources (201) and voices (191). 100 keys `Lang.*` name the
  transcription languages. No key has a translator context.
- **The web's** `strings.{en,es}.json` (209 and 216 KB) are generated from them (`CrossVoiceClipper.Tests --generate-web`) and imported
  whole into the bundle; with 30 they are loaded per language when chosen.
- **`tools/localization/`**: 32 scripts that write new texts as `key: (English, Spanish)` pairs into both catalogs, one per slice.
  They stay for Spanish and English; the other languages come through the record of §5.
- **Tests that hold two languages:** the same keys and placeholders in both catalogs, the splash's phrases, the 100 language names,
  no literal text in XAML (`SourceTests.cs`); every text the Engine chooses exists in both (`AssistantTests.cs`); the web catalogs not
  stale (`WebGeneration.cs`); the guide's parity (`AssistantTalkTests.cs`); the launch page and `--saved-language` (`PlatformTests.cs`).
  25 of the 26 Playwright specs run each check in Spanish and in English with the expected texts written in; `tools/ui-render` takes
  `--es` or `--en`; `tools/wiki/Build-WikiImages.ps1` draws both languages' images; `Test-Installer.ps1` and `Test-LinuxPackage.sh`
  read both languages' output. The full matrix stays in two languages; each other language gets the catalog checks of §5.2, every
  screen drawn off screen once, and one Playwright pass of the main pages.

### 3.3 Formatting, plurals and sorting

- **Cultures:** `Loc.CultureFor` gives `es-ES` or `en-US` and `SetLanguage` sets the thread's culture with it (Overlay never does, §2.1);
  the web's `locale()` the same. §4 has what other cultures bring (calendars, separators).
- **Plurals:** `.One` and `.Other` only (`Loc.Plural`, `AssistantWords.Plural`, `i18n.ts plural`), 145 pairs. Polish, Czech, Slovak,
  Romanian, Russian, Ukrainian and Arabic need more forms; `Time.Minutes`, `Time.Hours` and `Time.Days` have no plural at all.
- **Units:** `Display.Bytes` and the assistant's facts write «GB» and «MB» after the number; kept in every language, as Overlay keeps
  `GiB`.
- **Folding and order:** the Library's order (`LibraryOrdering.cs`, `library/order.ts`), its search, the categories' search and
  `TextRepeats` lowercase, remove every combining mark and compare by code point. That removes Thai's and Hindi's vowel signs, splits
  Japanese voiced kana, orders Han text by code point and puts å, ä and ö where Swedish and Finnish do not. They need the language's
  own collation for order (`CompareInfo` and `Intl.Collator` with the interface's culture) and a folding that removes marks only in
  Latin, Greek and Cyrillic text.
- **Sentence case:** a few texts lower the first letter of a name to fit it in a sentence (`ExportViewModels.cs`,
  `ComposerViewModels.cs`, `exports/text.ts`, `composer/text.ts`), wrong for German nouns; the catalogs give the sentence whole instead.

### 3.4 The clips' translation and the exports

- **The target language** of D32 is the saved interface language (`ClipperEngine.Extraction.cs`, `ClipperEngine.Composer.cs`), but
  `ClipClassifier.TranslateAsync` names it «Spanish» or «English» only: as written, every new language would get English translations.
  It needs each language's English name in the prompt.
- **Same language, translated anyway:** a file's language is Whisper's code (`pt`, `zh`, `no`, `yue`) and the interface's would be
  `pt-BR`, `zh-Hans` or `nb-NO`; the `!=` comparisons would translate Portuguese into Portuguese. The comparison goes by the base
  language.
- **Storage:** one translation per clip with its language (`translation`, `translation_language`). A clip translated into another
  language is not shown, and is translated again, 50 at a time while that project's extraction runs, over the old one; switching back
  translates again.
  With two languages that rarely mattered; with thirty a language change costs a project's whole translation again, on the card.
- **The export catalog** records the translation's language in JSON; the CSV has no such column, and uses `;` with a decimal comma only
  for Spanish (`CatalogWriter.Csv`), so French, German, Russian and the rest get a comma separator and a decimal point, which their
  spreadsheets read badly. The list separator goes by the culture.
- **Export file names** keep only ASCII letters (D119, `ExportNames.JoinWords`): a character or category named in Japanese, Russian or
  Arabic becomes «Character» or «Category», and the text part comes out empty. That holds already today for any user who names in those
  scripts; with those interfaces it becomes common. A transliteration, or the clip's number alone, is a choice for I2. The composed clip's
  suffix «_compuesta» is Spanish in every language.

### 3.5 Text outside the catalogs

- **English on purpose, unchanged:** the reports' events (D138), the licence notices, and the model's reasons for a clip (written in
  English by the model and shown in the Library in every language).
- **Hard-coded:** the default export folder «Exportaciones» or «Exports» (`ClipperEngine.Exports.cs`); the fallback names «Character»,
  «Category», «Export» and the CSV's «yes» and «no»; the Host's English lines on the console; the Windows shortcut name
  «… en el navegador» in `Build-Candidate.ps1`; the issue form's language line (`ReportIssue.cs`, `issues/text.ts`).
- **Fallbacks that pick Spanish:** a category without a text in the interface's language shows the first one stored, which is Spanish
  (`CategoriesViewModels.cs`, `categories/display.ts`); with a third language that becomes «the English one, then the user's own».

### 3.6 Categories and templates

- **The built-in templates** (`builtin-templates.json`, written by `tools/categories/build_builtin.py` for `es` and `en`): «Game
  communication» with 18 categories and «Squire Boy» with 29, each with a definition, three examples and an exclusion in both languages,
  about 2,400 English words. Template, category and group names are English everywhere and not translated, since they name the exported
  files and the `.cvo` commands (D70); the templates' descriptions are catalog keys.
- **The suggestions** (`category-suggestions.json`): 50 in 6 groups, labels and texts in both languages, about 1,900 English words, and
  164 aliases in English and Spanish that the search matches.
- **A user's own text** is stored under `*` without a language; classification reads the English, or the user's text translated once
  into English (D104, any language). So classifying needs nothing per language; only showing the built-in texts does.

### 3.7 Fonts, direction and fixed sizes

- **Fonts:** `Theme/Typography.xaml` «Noto Sans, Segoe UI», `theme.css` «Noto Sans», «Segoe UI», sans-serif, the launch page
  «Segoe UI», «Noto Sans», system-ui: nothing named for the seven scripts Noto Sans lacks (§4). No Desktop window sets its `Language`
  (only the splash does), so Japanese text would be drawn with Chinese forms. The wiki's animated captions are drawn in Segoe UI.
- **Direction:** nothing runs right to left. `FlowDirection` appears twice, as a trick to right-align the assistant's buttons and as a
  fixed left-to-right in the waveform; the web sets `lang` but never `dir`, and `theme.css` has about 100 physical left and right
  properties and no logical ones.
- **Fixed sizes:** 281 fixed widths and 153 fixed columns in the Desktop's XAML, a 180 px sidebar in both clients, the first start's and
  Ajustes' columns, the splash at 300 × 340 with two lines of 20 characters, the uninstall form at 460 × 220, and uppercase with letter
  spacing in three web styles (wrong for scripts without case). The off-screen drawings of §4 find which of them cut a language's text.

### 3.8 The installer, the Linux scripts and the launch page

- **`tools/release/clipper.iss`:** `[Languages]` holds English and Spanish; 9 and 20 of Inno's own messages are changed; about 25
  custom messages per language for the uninstall's question, written twice; both web shortcut names; `UninstallText` accepts `es` or
  `en`. Inno Setup 6.7.3, installed here, ships 23 of the 30 (English as its default, Arabic, Thai, Japanese, Korean and the European
  ones); Greek, Hindi, both Chinese, Vietnamese, Indonesian and Romanian have none there and need a messages file of their own,
  translated like the catalogs (Inno's unofficial ones are a download).
- **`install.sh` and `uninstall.sh`:** 26 and 19 lines in two languages as `case "$lang:$key"`, the system's language read as
  «`es*` or English», `Host --saved-language` accepted only as `es` or `en`, yes or no read from `[SsYy]`, and the menu entry with
  `Comment` and `Comment[es]`. Thirty languages there mean a table per language in the script, or the Host printing the lines.
- **The launch page** (`Host/LaunchPage.cs`) reads its `Launch.*` keys from the embedded catalogs and picks Spanish only when the
  browser's first language is Spanish; it sets `lang` and no font for the other scripts.

### 3.9 The guide and the assistant

The guide is §6. The assistant (§7) decides by language in `AssistantTongue`, `AssistantChat`, `AssistantLanguage`, `AssistantCheck`,
`AssistantTables`, `AssistantRepeatWords`, `AssistantWebWords`, `ClipperEngine.AssistantTalk.cs`, `ClipperEngine.AssistantActions.cs`,
`ClipperEngine.AssistantDraft.cs`, `ClipperEngine.AssistantLook.cs`, `TemplateWriter`, `TemplateDraft`, `GuideBook`, `GuideSearch`,
`ScreenNames` and `WikiSites`, and in the web's `assistant/Assistant.tsx` and `assistant/Draft.tsx`.

## 4. What each language needs

| Code | Language | Script and direction | Plural forms | Font (both clients ship Noto Sans) | Inno Setup | Notes |
| --- | --- | --- | --- | --- | --- | --- |
| fr, de, it, nl, sv, da, nb-NO, fi, id | French, German, Italian, Dutch, Swedish, Danish, Norwegian Bokmål, Finnish, Indonesian | Latin, left to right | one, other (fr and it also many; id other only) | Noto Sans | official (id: none) | Long words in German, Dutch and Finnish: the widest buttons and columns |
| pt-BR, pt-PT | Portuguese of Brazil and of Portugal | Latin | one, many, other | Noto Sans | official | Two catalogs; a message alone rarely tells them apart |
| pl, cs, sk, hu, ro, tr | Polish, Czech, Slovak, Hungarian, Romanian, Turkish | Latin with their letters (ł, ř, ő, ș, ğ, ı) | pl one, few, many, other; cs, sk, ro one, few, other; hu, tr one, other | Noto Sans | official (ro: none) | `ı`/`I` and `i`/`İ` in Turkish: case-folding with the invariant culture, never Turkish rules, for keys and searches |
| vi | Vietnamese | Latin with stacked marks | other | Noto Sans | none | Its letters are above U+024F (the assistant's script rule) |
| el | Greek | Greek | one, other | Noto Sans | none | |
| ru, uk | Russian, Ukrainian | Cyrillic | one, few, many, other | Noto Sans | official | і, ї, є, ґ tell Ukrainian; otherwise a short message is ambiguous |
| ja | Japanese | Kana and kanji, no spaces | other | Yu Gothic UI on Windows | official | Han glyphs need the language set on the element; NFD splits dakuten (が → か + ◌゙) |
| ko | Korean | Hangul, spaces | other | Malgun Gothic | official | |
| zh-Hans, zh-Hant | Chinese, simplified and traditional | Han, no spaces | other | Microsoft YaHei UI, Microsoft JhengHei UI | none | Two catalogs; told apart by their characters |
| hi | Hindi | Devanagari | one, other | Nirmala UI | none | Vowel signs and virama are combining marks: removing marks breaks words |
| th | Thai | Thai, no spaces between words | other | Leelawadee UI | official | Vowel and tone marks are combining marks; .NET's `th` culture brings the Buddhist calendar (2569) |
| ar | Arabic | Arabic, **right to left** | zero, one, two, few, many, other | Segoe UI | official | Mirrored layout; .NET's `ar` culture brings the Umm al-Qura calendar (13/07/48 for 22/12/2026) |

- **Fonts.** The Noto Sans both clients bundle (`Fonts/` and `public/fonts/`, the same files) covers Latin with every letter these
  languages use, Greek, Cyrillic and Vietnamese: 23 of the 30. Arabic, Devanagari, Thai, Hangul, kana and Han are not in it. Windows 10
  and 11 ship a font for each of them (checked on this PC: Yu Gothic, Microsoft YaHei, Microsoft JhengHei, Malgun Gothic, Leelawadee UI,
  Nirmala UI, Segoe UI), and WPF falls back to Windows' fonts for a script its named fonts lack, but picks Japanese or Chinese forms of
  the same characters only when the element's `Language` is set (as Overlay does; to see drawn in I1). The browser on Windows finds the same fonts. **On Linux** what draws them is whatever the
  distribution installed: to check on the Kubuntu PC (`fc-list :lang=ja` and the others), not inferred. Bundling Noto Sans Arabic,
  Devanagari and Thai would add little; Noto Sans CJK for four regions would add tens of megabytes. Any font is a download, so none is
  added without deciding it.
- **Calendars and numbers.** Clipper's `Loc` sets the thread's culture, which Overlay never does. In Windows' .NET, `ar` and `ar-SA` use
  the Umm al-Qura calendar and `th` the Thai Buddhist one, so a date written with the thread's culture comes out in another year; `fa`
  would add a third. Numbers in `nb-NO` and `pt-PT` group with a narrow space. Read with Windows PowerShell's .NET; .NET 10 reads ICU's
  data, so it is checked again in I1.
- **Text width.** German, Dutch, Finnish and Russian buttons usually run 30 to 40 % longer than English, a common rule of thumb, not
  measured here; Japanese and Chinese are shorter but taller. Every screen is drawn off screen in each language (`tools/ui-render`) and checked for text cut or overlapping, as both
  clients' checks already do for two languages.

## 5. Making, checking and disclosing the translations

### 5.1 What is translated

| Text | Size in English | × 28 new languages |
| --- | ---: | ---: |
| The interface catalogs | 3,079 keys, about 18,300 words | about 512,000 words |
| The built-in templates (2, with 47 categories) and the 50 category suggestions | about 4,300 words | about 120,000 words |
| The guide (§6) | 15 pages, about 17,200 words | about 481,000 words |
| The installer and the Linux scripts | see §3.8 | |

### 5.2 How

1. **A context for each key.** The catalogs have none (no `<comment>` in either `.resx`). Clipper has what Overlay lacks, a second
   source in Spanish written by hand, and each key's place in the code. A context per key (where it shows, what it does, what a
   placeholder holds) is written once into a file beside the catalog, and the source hash covers the English, the Spanish and the
   context, so a change to any of them makes the translations stale.
2. **A record per entry**, `translation-state.json` as Overlay's, with its statuses. A Spanish or English text is never recorded: those
   two stay hand-written.
3. **The translation**, in batches per language and area, from the English, the Spanish, the context, a glossary of Clipper's own words
   (clip, doubtful, published, source, voice sample, template, Compositor…) and Overlay's translation of every word the two products
   share. Three ways:
   - **A** · a large language model during development, outside Clipper, each entry checked for meaning when it is written
     (`ai-reviewed`), and a separate read of warnings, deletions, limits, permissions and privacy texts (`context-reviewed`), as
     Overlay. Nothing runs on my graphics card.
   - **B** · Clipper's own local model, through a tool like Overlay's `local_translate.py`: hours of the card, and a 2-bit model writes
     worse than a large one in most of these languages (inferred, not measured).
   - **C** · people who speak each language: the only `native-reviewed`; slow and paid, and every later change waits for them.
4. **The checks, all automatic, in the test suite:** the same keys in every catalog; the same named placeholders (`{name}`, `{count}`);
   every plural form a language needs; protected names (Clipper, CrossVoice, Overlay, `.cvo`, model and format names) unchanged;
   units unchanged; no text left in English without a recorded reason; no letter outside the language's script (the slip the template
   writer already guards against, §7.6); the web catalogs generated from the same files (`--generate-web`); and each screen drawn in each
   language for cut text.
5. **The language's own look** in a candidate: I can only judge the layout of a language I do not read, so what the screen shows in
   Japanese or Arabic is a visual check, not a check of the words.

### 5.3 How what is missing is disclosed

- **In the build:** the catalog check lists, per language, the missing, stale and unchecked entries. A release does not ship a language as
  complete with any of them; either it waits for them, or the selector marks that language «parcial» in its own words.
- **In the program:** for the 28 new languages, a missing key shows the English text and is counted in Diagnostics, as Overlay does; for
  Spanish and English a missing key stays the «[key]» the tests catch today. Under the language selector, one line in the chosen
  language says that its translation was made by a language model and has not been read by a native speaker, until it has.
- **In the record:** no status is ever raised by a tool; `native-reviewed` only with a name and a date.
- **For later slices:** a slice that adds text adds it to the Spanish and English catalogs in the same slice. For the other 28 there
  are two ways: the same slice too (every slice pays its translation), or before each release (a slice adds its keys in Spanish and
  English, the 28 catalogs show English for them and the catalog check lists them as stale until the release's batch). Choice 3.

## 6. The guide in every language

The guide is `docs/wiki/`, 15 pages in each language (about 17,200 English and 17,600 Spanish words) with 78 screenshots (14 MB) taken in
each page's language. It is embedded in the Engine (`GuideBook`), held parallel by tests (the same sections, the same names in bold, each
name in the catalogs), and D264 makes every change of Clipper update its pages in both languages in the same change.

| Way | What it gives | What it costs |
| --- | --- | --- |
| **A · Translated, all 28** | A guide to read and an assistant that answers from its own language | About 481,000 words once; every later change of a page in 30 languages (D264); 78 screenshots × 28 (about 200 MB) or the English ones kept |
| **B · Spanish and English only; the assistant answers from the English in any language** (preferred) | The assistant explains in the user's language, naming buttons as their screen does | The section's bold names mapped to the screen's language by catalog key (`GuideBook.OnScreen` already maps between the two languages, by position); the search led by the model's English reading of the question (`asked`, already passed today); the public wiki stays in two languages |
| **C · B now, A for a first group later** | A readable guide where there are users | A's cost per language chosen |

With B, what someone who reads neither Spanish nor English cannot do is read the guide outside the assistant. The wiki's sidebar can say
in each language that the assistant answers questions in it.

## 7. The assistant

### 7.1 Detecting a message's language among 30

`AssistantTongue.Of` counts Spanish and English everyday words, adds two for `¿¡ñ` or an accent, and gives null when they tie; quoted text
is left out. `Asked` reads «¿me hablas en español?» and «in English, please». Among 30 the same idea works in two steps, written and
tested without any model:

1. **The script decides 10 of the 30:** Arabic, Devanagari, Thai, Hangul (Korean), kana (Japanese), Greek. Han without kana is Chinese,
   simplified or traditional by a table of characters that differ; Cyrillic is Ukrainian with і, ї, є or ґ, otherwise Russian.
2. **Latin script, the other 20: letters, then everyday words.** Letters narrow it (ł ą ę ż Polish, ř ě ů Czech, ő ű Hungarian, ș ț ă Romanian, ğ ş ı
   Turkish, Vietnamese tone letters, ñ ¿ ¡ Spanish, ã õ Portuguese, ß German, å Nordic, ø æ Danish or Norwegian), then a list of about 80
   everyday words per language decides, as today.

- **What cannot be told from a line:** Brazilian from European Portuguese, Danish from Norwegian, Czech from Slovak in many messages,
  simplified from traditional Chinese in a short one, Russian from Ukrainian without those letters. Then the interface's language
  decides when it is one of the pair, else the more common one.
- **A tie or nothing to go by** (a name, «ok»): the language of the conversation so far, then the interface's, as today.
- **Asking for a language** in any of them: each language's name in its own words and in Spanish and English («日本語で», «auf Deutsch»,
  «in Japanese»).
- **Measured** on 40 short messages per language taken from the translated M8 and M7.1 sets: right at least 38 of 40, and never a wrong
  script.
- Alternatives considered: a downloaded language-identification model (a download, and a short line is its weak case too); asking the
  model (it changes M8's first request).

### 7.2 Answering in it

- **The line that sets it.** M7.1's request ends «ANSWER IN SPANISH (español, de tú)» or «ENGLISH»; M7.3's has the same
  (`AssistantTables.Asking`); M8's first request says «ANSWER LANGUAGE: Spanish» with Clipper's Spanish words, or «English». For the
  others: «ANSWER IN JAPANESE (日本語, polite)», with the register Overlay's website uses (du, vous, вы, Anda…). **Spanish and English keep
  their bytes**, so M8's and M7.1's measurements stand for them; every other language is new to both requests and is measured (§7.8).
- **Clipper's words.** The Spanish lists (`AssistantLanguage.SpanishWords`, the two lines in `ToldFacts`, `AssistantTables.SpanishWords`)
  tell the model what the pages call a doubtful clip, a source or a template. For the 28 they are made from the catalogs by key (the
  page names, «dudoso», «publicado», «plantilla» and the rest each have one), so they follow the translation and cost nothing more; the
  Spanish lists stay as they are.
- **The facts' numbers** are written with the answer's culture (`ToldFacts` uses es-ES or en-US): any culture works, with the calendar
  fixed to the Gregorian one (§4).
- **Changing Clipper's language by asking** is the verb `settings.language` with the slot values «Spanish» and «English» in M8's
  grammar (`AssistantLanguage.Fixed["interface"]`, read in `ClipperEngine.AssistantActions`). Thirty values change the grammar of
  every first request, so M8 is measured again with both models (§7.8). The other way, leaving that verb for Spanish and English only,
  keeps M8's bytes but leaves the other 28 to the Settings page.

### 7.3 The sentence check (`AssistantCheck`) and the cleaning of the first request's text

- **The script rule** drops a sentence with any letter above U+024F that neither the question, the earlier answers nor the given guide
  and facts hold. With the guide and the facts in English, a Greek, Russian, Arabic, Hindi, Thai, Japanese, Korean, Chinese or Vietnamese
  answer keeps only the sentences whose every letter happens to be in the question: most are dropped. The rule is there for a model that
  slips into Chinese; it becomes «a letter of a script that is neither the answer's language's nor in
  the given text».
- **`AssistantLanguage.Key`** removes combining marks after decomposing and splits at anything not a letter. For Spanish that folds
  accents; it also turns Japanese が into か, breaks Hindi and Thai words, and gives one «word» per run of Japanese, Chinese or Thai
  text, which has no spaces. Names, numbers in words, the guide search and the language detection all read words through it. For
  those scripts it keeps the marks and splits by characters (two at a time for Han and kana, Thai by its own breaks).
- **Numbers in words** (`AssistantCheck.NumberWords`, `AssistantLanguage.NumberWords`) exist in Spanish and English: a sentence that
  says «siete» where Clipper said 7 is caught, and the first request's short text leaves out a sentence that gives a quantity in words.
  For 28 more languages the same tables are written once (two to twenty, tens, hundred, thousand, half, dozen: about 35 words each,
  checked against each language's own spelling of numbers), and Chinese and Japanese numerals inside words need the character split
  above. Digits are already language-free, and the culture's separators are read as today.
- **What it says that it has done** is read by Spanish and English patterns («he…», «voy a…», «I've…», «done», «listo»), and so are the
  buttons named by their kind («el botón…», «… tab») and the half sentences (`Hanging`). For 28 languages these patterns would have to
  be written and measured each. M7.3 already answers with the model's own check, which can only take words out, and without
  `AssistantCheck` (D277). For the other languages that check, the script rule and the figures' rule could stand in for the patterns,
  measured like M7.3's.

### 7.4 The guide search

`GuideSearch` stems Spanish and English words by hand, drops their stop words and joins synonyms per language. For a question in another
language the search runs on the first request's English reading of it (`asked`), which the search already takes, and the model picks the
sections by their titles; with way B of §6 the sections given are the English ones, with their names mapped to the screen's.

### 7.5 What answers by Clipper's own words

`AssistantRepeatWords` (a question or an order about repeated sources, read before the model) and `AssistantWebWords` (a template from a
wiki or someone's lines, read when the first request could not answer) decide by Spanish and English words, read through `Key`. In
another language a question about repeats goes to the model as any other, and a template from a wiki gets the first request's «cannot»
alone. Their words are written per language, or the first request's English reading (`asked`) is matched instead. This is measured
with the rest.

### 7.6 The template draft and the wikis (M6.1, M6.2)

- The draft writes each category in English, which classifies, then in Spanish from it (`TemplateWriter.SpanishForm`, instructions for
  Spain's Spanish, «vosotros», a check that every word is Spanish). For another interface language the second step becomes «in the
  interface's language», with each language's own instructions and its own check, or the draft shows the English for them.
- `OtherLetters` refuses any letter outside Basic Latin, Latin-1 and Latin Extended-A, so even a Romanian «ș» or a Vietnamese text is
  sent back as wrong; it becomes per script.
- The NAME goes «in Spanish» or «in English»: it becomes the interface's language.
- M6.2's wikis are on Clipper's list (`WikiSites`) with English and Spanish Wikipedia; other Wikipedias are a later choice, under D272's
  permission.

### 7.7 The clips' translation (D32)

Each clip's text is translated by the local model into the interface language (Ajustes says so). With 30 languages that target can be any
of them; the prompt names the language and the 4B's quality in Thai or Hindi is unknown. A sample of 50 lines per language, translated and
read back into English, measures it. See §3.4 for what happens to translations made before a language change.

### 7.8 The two models, and how to measure them

| | Qwen4-35B-A3B IQ2_M (recommended) | Qwen 3.5 4B (light) |
| --- | --- | --- |
| What it does today | The first request (actions), conversation (M7.1), template drafts (M6.1), wikis (M6.2), looks (M7.3) | The first request and short texts only (`AssistantConverses`, `AssistantWritesFreely` say no) |
| Measured | Spanish and English only | Spanish and English only; it sometimes answers in English to Spanish (M8) |
| Known risk | A 2-bit model loses more outside English than in it (inferred, general experience with quantized models, not measured here) | A 4B in Thai, Hindi or Arabic (not measured) |

**How to measure, in this order, with bars written before each run:**

1. **M8 in every language, automatic.** The 200 requests of `research/m8-assistant/requests.json` translated into the 28 languages, each
   with the same right answer (an action and its values, or none). Names stay as they are. Same bars as M8 per language. About 5,600
   requests per model; at a few seconds each, a few hours of the card per model (inferred from M8 and M7.1 times).
2. **The answer's language, automatic:** every answer of steps 1 and 3 read by the detector of §7.1 (M7.1's bar: 108 of 110 in the
   question's language).
3. **Conversation, read:** a new set of 20 conversations per language from M7.1's kinds (how-to, project, follow, gap, out), asked of
   Qwen4 only. A conversation is graded by reading it; I read Spanish and English. Each answer is read in its language by a language
   model with the guide and the facts in front, plus its English back-translation that I can read; recorded as such, not as a native
   reading.
4. **What the check drops:** the sentences left out per language and why (script, number, name), against M7.1's «1 in 30».
5. **The clips' translation:** §7.7.

What passes is decided per language and per model: a language whose bars are not met answers in English with a line saying so, until it
does (Choice 5). Every run needs the card, so none starts while I am trying the assistant's candidate.

## 8. Cost of each part

Sizes compare with earlier slices: **S** like a correction (D280), **M** like a web-parity slice (L3.3), **L** like M7.1 with its
measurement. All inferred.

| Part | What it is | Size | Card time | What only I do |
| --- | --- | --- | --- | --- |
| Roster, setting, resolver, selector in both clients | `languages.json`, `Languages` from it, the first start from Windows' and the browser's preferred languages, the searchable selector with flags, the installer's saved value | M | — | Choose the selector's mockup |
| Plurals, cultures, order, fonts | CLDR forms in `Loc`, `AssistantWords` and `i18n.ts` (145 pairs grow their forms), the Gregorian calendar, presentation culture without changing the thread's, collation per culture and folding by script (§3.3), the CSV's separator per culture, `Language` on windows, font stacks per language | M | — | — |
| Catalog tooling | Contexts per key, the record, export, apply, validate, the checks of §5.2, lazy-loaded web catalogs | M | — | — |
| The interface in 28 languages | 3,079 keys each, way A | L (volume) | — (way A) | Look at a few screens |
| Installer and Linux scripts | 7 languages Inno Setup lacks, Clipper's own installer texts, the Linux scripts' texts, the launch page | S | — | One install in a language not mine |
| Built-in templates and suggestions | 97 categories × 28 for display | S | — | — |
| Right to left | Arabic in both clients (§3.7) | L | — | Choose mockups; look at it |
| The assistant's language plumbing | Detection, answer lines, Clipper's words from the catalogs, the check's script and number rules, `Key` for scripts without spaces, the search through English, the draft's second language, the language verb | L | — | — |
| The assistant's measurement | §7.8 | L | M8 × 28 × 2 models and a conversation set × 28: about 10–20 hours (inferred) | — |
| The clips' translation | The target's name per language, the base-language comparison (§3.4), its measurement | S | About an hour | — |
| Export names in other scripts | Choice 13 | S | — | — |
| The guide translated (way A of §6) | 15 pages × 28, and every later change × 30 | L now, then a share of every slice | — | — |

## 9. Proposed split

Each slice is cumulative, has its candidate and its acceptance before the next (D7).

| Slice | Content | What only I do |
| --- | --- | --- |
| **I1 · The foundation and one pilot language** | §8's first three rows; one Latin-script language whole (French or German, the widest) through the tooling, checks and screens, so the method is proved on one before 27; the fonts check on the Kubuntu PC | Choose the selector's mockup; wake the Kubuntu PC; try the pilot |
| **I2 · The interface in the other left-to-right languages** | 26 languages (all but Arabic), installer and Linux scripts, templates and suggestions shown in them, layout checks per language | Look at a candidate in Japanese and one long-word language |
| **I3 · Right to left** | Arabic in both clients with its mockups | Choose mockups; look at it |
| **I4 · The assistant and the clips in other languages** | §7 whole, measured; after the whole assistant's candidate is right to me (D263), since it changes the same files and M8's request | Nothing to read; decide what fails |
| **I5 · The guide in a first group** (only with way C of §6) | The chosen languages' pages and their screenshots | Choose the group |

I1 can start while the assistant's candidate is tried: it touches the catalogs, `Loc`, `i18n.ts` and the settings, not the assistant.
Every slice in between that adds text adds it in Spanish and English as today; Choice 3 decides when the others follow.

## 10. Choices

1. **Which languages:** all of Overlay's 30, so 28 new (preferred: the same list in both products, and the method costs the same per
   language), or a first group.
2. **How translations are made** (§5.2): A, a large language model during development with Overlay's statuses (preferred); B, Clipper's
   local model; C, native speakers.
3. **When new texts reach the other 28** (§5.3): before each release, with English shown and listed until then (preferred: slices stay
   small), or in the same slice.
4. **The guide** (§6): B, Spanish and English with the assistant answering from it in any language (preferred); A, translated whole; C, B
   now and a first group later.
5. **A language whose assistant measurement fails** (§7.8): it answers in English with a line saying so (preferred), or answers anyway
   marked unmeasured.
6. **Detecting the language** (§7.1): Clipper's own tables of scripts, letters and words (preferred), a downloaded model, or the model.
7. **Changing the language by asking** (§7.2): thirty values, with M8 measured again (preferred, since the other languages need M8's
   measurement anyway), or Spanish and English only.
8. **The sentence check in other languages** (§7.3): the script and figure rules plus the model's own check, measured (preferred), or
   claim patterns written per language.
9. **Arabic:** its own slice after the others (preferred), not offered before it; or left out.
10. **Fonts** (§4): Windows' and the system's fonts, with a check on Kubuntu (preferred); bundling Noto for the missing scripts is a
    download decided apart.
11. **The clips' translation** (§7.7): into any interface language, measured (preferred), or only Spanish and English with English for
    the others.
12. **The order** (§9): I1 now, I4 after the assistant's candidate (preferred), or everything after it.
13. **Export file names in other scripts** (§3.4): keep the letters of the name's own script, Latin names as D119 writes them
    (preferred: «Character_category1_.wav» tells nothing), a transliteration, or the clip's number alone.
14. **A clip's translation after a language change** (§3.4): one per clip, translated again as today (preferred: a real user rarely
    changes language, and nothing in the project's schema changes), or one kept per language.

Choices 1–3 and 12 shape I1; 13 and 14 I2; 4–8 wait for I4, 9 for I3, 10 for I1's Kubuntu check.

## 11. Limits

- The sizes and times of §8 are inferred from earlier slices, not measured.
- What the models do in other languages is not measured at all; the risk of a 2-bit model outside English is general experience.
- Windows' fonts were checked on this PC only; Linux's are not checked.
- The calendars were read with Windows PowerShell's .NET, not .NET 10.
- Overlay was read in place at its current state; its translations' quality is its own record, not a check of mine.
