namespace CrossVoiceClipper.Engine.Contracts;

/// <summary>What the assistant may do (D256, sheet 198): only answer, ask before each action, or do by itself what «Deshacer» takes back.</summary>
public static class AssistantModes
{
    public const string Off = "off";
    public const string Ask = "ask";
    public const string Auto = "auto";
}

/// <summary>The kinds of value in one of the assistant's texts, so each client writes it as it writes the rest: a name, a category's name
/// (in its own type), a number, a counted noun («.One», «.Other» of <see cref="AssistantValueDto.Unit"/>), bytes, seconds, a date,
/// another text of the catalogs, or a page's name, which is always the interface's: it is what I see on the screen.</summary>
public static class AssistantValueKinds
{
    public const string Text = "text";
    public const string Code = "code";
    public const string Number = "number";
    public const string Count = "count";
    public const string Bytes = "bytes";
    public const string Seconds = "seconds";
    public const string Date = "date";
    public const string Key = "key";
    public const string Page = "page";
}

public sealed record AssistantValueDto(string Kind, string Text, string? Unit = null);

/// <summary>A sentence of Clipper's in the assistant: a key of the catalogs and its values. With <see cref="Count"/> the key is the counted
/// form's («.One», «.Other»). The Engine decides what is said; the words are the catalogs'.</summary>
public sealed record AssistantTextDto(string Key, IReadOnlyDictionary<string, AssistantValueDto>? Values = null, int? Count = null);

/// <summary>A place in Clipper a link of the assistant opens: a page (<see cref="AssistantPages"/>), and in the Library its filters, or in Categorías a
/// template.</summary>
public sealed record AssistantPlaceDto(string Page, Guid? ProjectId = null, ClipState? State = null, Guid? VoiceId = null, string? CategoryId = null,
    string? Search = null, bool Coverage = false, bool AddSource = false, string? TemplateId = null);

public static class AssistantPages
{
    public const string Projects = "projects";
    public const string Categories = "categories";
    public const string Models = "models";
    public const string ExportProfiles = "exportProfiles";
    public const string Settings = "settings";
    public const string Issues = "issues";
    public const string Summary = "summary";
    public const string Sources = "sources";
    public const string Voices = "voices";
    public const string Extraction = "extraction";
    public const string Library = "library";
    public const string Composer = "composer";
    public const string Export = "export";
    public const string ProjectSettings = "projectSettings";
}

public sealed record AssistantLinkDto(AssistantTextDto Text, AssistantPlaceDto Place);

/// <summary>One figure of a table: what it is and how much, both Clipper's.</summary>
public sealed record AssistantFigureDto(AssistantTextDto Name, AssistantTextDto Value, bool Empty = false);

/// <summary>The figures under an answer, read by the Engine at that moment (D255): a heading, a grid of small counts or a list.</summary>
public sealed record AssistantFiguresDto(AssistantTextDto? Heading, IReadOnlyList<AssistantFigureDto> Cells, IReadOnlyList<AssistantFigureDto> Rows,
    IReadOnlyList<AssistantLinkDto> Links);

public enum AssistantStepState
{
    /// <summary>On its card, until I press.</summary>
    Waiting,
    /// <summary>Left unmarked in the plan, or the card was dismissed.</summary>
    Skipped,
    Running,
    Done,
    Undone,
    Failed,
    /// <summary>What it was about changed since it was proposed, so nothing was done.</summary>
    Changed,
}

/// <summary>A clip on a card (203 A): marked at first, with what it says.</summary>
public sealed record AssistantClipDto(string Id, string Text, string? Translation, long DurationMs, string? VoiceName, string? CategoryName, ClipState? State = null, long? Bytes = null, bool Exported = false);

/// <summary>M7.4 (215 A): a file on a card, to leave marked or not: its name and, in Clipper's words, why it is there (what it repeats and how much). M9.6: how long it is.</summary>
public sealed record AssistantFileDto(Guid Id, string Name, AssistantTextDto Note, long? DurationMs = null,
    AssistantTakesDto? Takes = null);

/// <summary>M9.6: what goes with a file that is removed, so the card's totals follow the ones left marked.</summary>
public sealed record AssistantTakesDto(int Phrases, int Clips, int Published, int Samples);

/// <summary>M9.5 (256 C): what a category would be for, in boxes to correct by hand before it is saved, and what its text says now; null when it has none.</summary>
public sealed record AssistantWordsDto(CategoryTextDto Text, CategoryTextDto? Now = null);

/// <summary>M9.5 (257 A): a phrase of the Compositor's on a card: its character and pieces, which is what is heard and sent to the Library, and the review's mark, 0 to 10; <see cref="LowScore"/> when
/// none reached the bar and the best are shown anyway.</summary>
public sealed record AssistantPhraseDto(string Id, Guid VoiceId, string Text, IReadOnlyList<ComposedPieceRef> Pieces, int? Score, string? Review, bool LowScore);

/// <summary>An action on a card: Clipper's own words for what it would do (<see cref="Title"/>, <see cref="Details"/>), its button, and
/// once done what it did. <see cref="Percent"/> and <see cref="Progress"/> while it runs; <see cref="Note"/> says why «Deshacer» could not;
/// <see cref="Error"/> is a typed error code.</summary>
public sealed record AssistantStepDto(
    Guid Id,
    string Action,
    AssistantStepState State,
    AssistantTextDto Title,
    IReadOnlyList<AssistantTextDto> Details,
    AssistantTextDto Button,
    IReadOnlyList<AssistantClipDto>? Clips,
    bool CanUndo,
    bool CanStop,
    AssistantTextDto? Progress,
    int? Percent,
    AssistantTextDto? Note,
    string? Error,
    IReadOnlyDictionary<string, string>? ErrorArgs,
    AssistantLinkDto? Link,
    // M7.4 (215 A): the files of an action about files, each with its mark; null for any other.
    IReadOnlyList<AssistantFileDto>? Files = null,
    // M9.5: a category's text to correct before saving it (256 C), and the Compositor's phrases (257 A), marked as the clips are; null for any other.
    AssistantWordsDto? Words = null,
    IReadOnlyList<AssistantPhraseDto>? Phrases = null,
    // M9.5 (258): what it would do, as rows with their names; and a second button that does it another way (the Library's folder without moving the projects).
    IReadOnlyList<AssistantRowDto>? Rows = null,
    AssistantTextDto? Other = null);

/// <summary>M9.5 (258): a row of a card: its name, and what it says, one under another; <see cref="Checked"/> for what Clipper looked at and is right.</summary>
public sealed record AssistantRowDto(AssistantTextDto Name, IReadOnlyList<AssistantTextDto> Values, bool Checked = false);

/// <summary>A card (196 B, 203 A, 204): one action, a plan of several, or a deletion, which is always alone. <see cref="Open"/> until it is
/// used or dismissed: it works once.</summary>
public sealed record AssistantCardDto(Guid Id, bool Deletes, bool Open, Guid? ProjectId, IReadOnlyList<AssistantStepDto> Steps);

/// <summary>The kinds of line of a text of the guide or of the model's (M7.1): a paragraph, an item of a list, a numbered step, a heading and a line of code.</summary>
public static class AssistantLineKinds
{
    public const string Text = "text";
    public const string Item = "item";
    public const string Step = "step";
    public const string Head = "head";
    public const string Code = "code";
}

/// <summary>How a piece of a line is written: as the rest, in bold (a name on the screen), as code (a category, a file's name), or as the page a fact comes from, a link beside it (259 A).</summary>
public static class AssistantSpanStyles
{
    public const string Plain = "";
    public const string Bold = "bold";
    public const string Code = "code";
    public const string Source = "source";
}

/// <summary>A piece of a line. <see cref="Address"/>: with <see cref="AssistantSpanStyles.Source"/>, the https page it opens in the browser.</summary>
public sealed record AssistantSpanDto(string Text, string Style = AssistantSpanStyles.Plain, string? Address = null);

/// <summary>A line of the guide or of the model's words: its kind, its pieces, a step's number and how deep it is inside another list.</summary>
public sealed record AssistantLineDto(string Kind, IReadOnlyList<AssistantSpanDto> Spans, string? Mark = null, int Level = 0);

/// <summary>A section of the guide to unfold in the conversation (205 B), by its id, with its page and heading.</summary>
public sealed record AssistantGuideLinkDto(string Id, string Page, string Heading);

/// <summary>Sections of the guide (199, 206): the ones an answer used, or, with <see cref="Found"/>, the ones the search found, before the model answers or without one.</summary>
public sealed record AssistantGuideDto(bool Found, IReadOnlyList<AssistantGuideLinkDto> Links);

/// <summary>A section of the guide as it is read, in the language asked, its buttons named as on the screen.</summary>
public sealed record AssistantGuideSectionDto(string Id, string Page, string Heading, IReadOnlyList<AssistantLineDto> Lines);

/// <summary>Where a category of a template's draft is (207): its turn to be written has not come, it is being written, it can be reviewed, or the model failed on it.</summary>
public enum AssistantDraftState { Waiting, Writing, Ready, Failed }

/// <summary>A category of a template's draft (197 A, 208): its mark, its name, kind and sounds, its texts in the draft's language, where they come from and what is worth
/// a look in it, each in a sentence of Clipper's.</summary>
public sealed record AssistantDraftCategoryDto(string Id, string Name, string Kind, IReadOnlyList<string> SoundGroups, CategoryTextDto Text, bool On, AssistantDraftState State,
    AssistantTextDto? From, IReadOnlyList<AssistantTextDto> Looks);

/// <summary>A template being drafted from a list (M6.1): it is not a template until <see cref="Ready"/> of its categories are saved with «Crear plantilla». <see cref="Left"/> are the ones
/// marked and not written yet, <see cref="Done"/> of <see cref="Total"/> the ones written since it started, while <see cref="Writing"/>. <see cref="Notes"/> are small notes: the extraction
/// that waits, or which model writes better.</summary>
public sealed record AssistantDraftDto(Guid Id, string Name, string Language, bool Writing, int Done, int Total, int Left, int Ready, IReadOnlyList<AssistantDraftCategoryDto> Categories,
    IReadOnlyList<AssistantTextDto> Notes, string? ErrorReason = null, IReadOnlyList<AssistantDraftPageDto>? Pages = null);

/// <summary>M6.2: a wiki page a draft was written from, with its wiki and the licence the wiki states.</summary>
public sealed record AssistantDraftPageDto(string Title, string Address, string Wiki, string Licence, string? LicenceAddress);

/// <summary>A change of a draft's category: its mark, or what Categorías changes of one.</summary>
public sealed record AssistantDraftCategoryRequest(bool? On = null, CategoryUpdateRequest? Change = null);

/// <summary>What is left of a draft to be written, or one category once more (<see cref="Category"/>), with a few words that say what it is.</summary>
public sealed record AssistantDraftWriteRequest(string? Category = null, string? Words = null);

/// <summary>A piece of an answer, one of: Clipper's sentence, the model's words as lines, the figures, a link, a card, the notice that there is no language
/// model, sections of the guide, a small note of Clipper's about the answer, or a template's draft. With <see cref="Paste"/>, <see cref="Open"/> is the https address
/// «Abrir en el navegador» opens beside «Pegar el texto»: where a template's lines are, on a site Clipper does not read (D283); <see cref="Search"/>, what «Buscar en el navegador»
/// opens, a search engine's page with the search written, for me to search myself; without <see cref="Paste"/>, only that button. <see cref="Sources"/>: the pages an answer to a question comes from
/// (236 B). <see cref="Code"/>: the files of Clipper's own code and documents it comes from (259 A).</summary>
public sealed record AssistantBlockDto(AssistantTextDto? Text = null, IReadOnlyList<AssistantLineDto>? Lines = null, AssistantFiguresDto? Figures = null,
    AssistantLinkDto? Link = null, AssistantCardDto? Card = null, bool NoModel = false, AssistantGuideDto? Guide = null, AssistantTextDto? Note = null, AssistantDraftDto? Draft = null,
    AssistantWebDto? Web = null, bool Paste = false, AssistantLooksDto? Looks = null, string? Open = null, string? Search = null, IReadOnlyList<AssistantDraftPageDto>? Sources = null,
    AssistantCodeDto? Code = null);

/// <summary>M9.1 (259 A): the files of the installed version an answer about how Clipper works comes from. Each opens on GitHub at the lines read, as they were in this very version;
/// <see cref="AssistantCodeFileDto.Address"/> is null in a build that does not know what it was made from.</summary>
public sealed record AssistantCodeDto(string Version, IReadOnlyList<AssistantCodeFileDto> Files);

public sealed record AssistantCodeFileDto(string Name, string Folder, int FromLine, int ToLine, string? Address);

// ------------------------------------------------------------------ M7.3: the assistant looks for itself (D276)

/// <summary>What a look of the model's is: a query of the tables, a file read, the comparison of what is said, or a search of the guide.</summary>
public static class AssistantLookKinds
{
    public const string Query = "query";
    public const string Read = "read";
    public const string Compare = "compare";
    public const string Guide = "guide";
    /// <summary>D293: the model looked again at a part of one of the question's images; its words are the image's number.</summary>
    public const string Zoom = "zoom";
    /// <summary>M9.1 (D301): Clipper itself, as the program knows it: its version, what it is made of, the models and the graphics card.</summary>
    public const string Clipper = "clipper";
    /// <summary>M9.1 (D301): the installed version's own code and documents: a search of them, by its words, or a file read, by its path.</summary>
    public const string Code = "code";
    public const string File = "file";
}

public enum AssistantLookState { Going, Done, Failed }

/// <summary>A look, in Clipper's words, never the query itself: the tables it read (their names in the databases), the file, comparison or search it was about, and what it
/// found by Clipper's count (rows, lines read, pairs, sections).</summary>
public sealed record AssistantLookDto(string Kind, IReadOnlyList<string> Tables, string? Words, int? Found, AssistantLookState State);

/// <summary>The looks of one answer (D276): in order, with how many it may take (<see cref="MostLooks"/>, 0: no limit). <see cref="Looking"/>: it is looking; <see cref="Checking"/>: it
/// is checking its answer against what it looked at; <see cref="Ended"/>: it has answered. M9.3 (D300): <see cref="More"/> waits for my press at the limit, by <see cref="Id"/>, to go on
/// with <see cref="Next"/> more (0: then no limit) or to answer with what it has.</summary>
public sealed record AssistantLooksDto(bool Looking, bool Checking, bool Ended, int Used, int MostLooks, IReadOnlyList<AssistantLookDto> Looks, Guid? Id = null, bool More = false, int Next = 0);

// ------------------------------------------------------------------ M6.2: wiki pages and searches for a template (D272)

/// <summary>The kinds of request to a wiki: a search, or reading one page.</summary>
public static class AssistantWebKinds
{
    public const string Search = "search";
    public const string Page = "page";
    /// <summary>D283: a card of a game: Wikidata's (its wikis and its Steam application) or Steam's store (its application).</summary>
    public const string Card = "card";
}

/// <summary>D283 (235 A): where a request went, as its row's mark says: a wiki (Wikidata's card among them), Steam, or a page of the web.</summary>
public static class AssistantWebSources
{
    public const string Wiki = "wiki";
    public const string Steam = "steam";
    public const string Web = "web";
    /// <summary>M9.2: Clipper's own releases and issues, on GitHub.</summary>
    public const string GitHub = "github";
}

/// <summary>Where a request to a wiki is: going, read, refused (by the wiki, or never sent because Clipper's rules do not let it go), not there, failed, or stopped.</summary>
public enum AssistantWebState { Going, Read, Refused, Missing, Failed, Stopped }

/// <summary>A request to a wiki (221 A, D274): its site (the address's host) and wiki, the licence the wiki states, and its exact words or the page's title. <see cref="Note"/> says
/// how it ended: how many pages a search found, how much of a page was read, or why nothing went. <see cref="Address"/> is the page to open in the browser, https only.</summary>
public sealed record AssistantWebRequestDto(Guid Id, string Kind, string Site, string Wiki, string Licence, string Words, AssistantWebState State, AssistantTextDto? Note, string? Address,
    string Source = AssistantWebSources.Wiki);

/// <summary>The wiki requests of one template (D273, D274): in order, with how many went against Clipper's limit. <see cref="Auto"/>: it started in «Revisión automática»;
/// <see cref="Asks"/>: «Preguntar cada vez» waits for my press on the template's one question; <see cref="Thinking"/>: the model is choosing what to search or read, or writing the
/// categories; <see cref="Writing"/>: the draft is being made; <see cref="Ended"/>: it made its draft, found nothing, or was stopped. D283 (233 A): <see cref="Widen"/> waits for my
/// press to go beyond the wikis, <see cref="More"/> to go on after <see cref="MostRequests"/> (0: no limit), with <see cref="Next"/> more (0: then no limit); <see cref="Level"/>
/// is 1 in the wikis, 2 beyond them. M9.2 (D304): <see cref="Purpose"/> is what they are for: a template's «lines», a question about a «series», or «clipper» on GitHub.</summary>
public sealed record AssistantWebDto(Guid Id, bool Auto, bool Asks, bool Thinking, bool Writing, bool Ended, int Used, int MostRequests, IReadOnlyList<AssistantWebRequestDto> Requests,
    bool Widen = false, bool More = false, int Level = 1, int Next = 0, string Purpose = "lines");

public enum AssistantTurnState
{
    /// <summary>Waiting for the extraction's request going on (199).</summary>
    Waiting,
    /// <summary>The model is being loaded.</summary>
    Loading,
    Answering,
    /// <summary>The answer is being written: what is ready of it is already in the turn's blocks (206).</summary>
    Writing,
    /// <summary>A pasted list is being read into categories (M6.1).</summary>
    Listing,
    Done,
    /// <summary>Stopped by hand; with blocks, what it had written stays.</summary>
    Cancelled,
    /// <summary>No answer; why in <see cref="AssistantTurnDto.ErrorReason"/>: "time", "llm", "unreadable", "load", "project" or "other".</summary>
    Failed,
}

// ------------------------------------------------------------------ images with a question (D292)

/// <summary>An image pasted in the assistant, kept in the Engine's memory only: its id, to ask with it and to show it again, and its size in pixels.</summary>
public sealed record AssistantImageDto(Guid Id, int Width, int Height);

/// <summary>Whether the active model reads images: it does and its image reader is on this PC; it does but the reader is not downloaded; or this model reads none.</summary>
public static class AssistantImageStates
{
    public const string Ready = "ready";
    public const string Missing = "missing";
    public const string Model = "model";
}

/// <summary>What the panel needs before an image is pasted (248 A, 251): whether images can go (<see cref="AssistantImageStates"/>), how many go with one question on this PC (10,
/// fewer with a smaller context), what a pasted image may be once the client has written it as PNG, and the image reader's size.</summary>
public sealed record AssistantImagesDto(string State, int Most, int MaxSide, int MaxBytes, long ReaderBytes);

/// <summary>A question and its answer. <see cref="Go"/> is a page to open at once, for a request that only opens or filters. <see cref="Language"/> is
/// the one Clipper's texts in it are said in: the answer's (D262), or the screen's when the active model answers in English a message in another language (D296). <see cref="PastedLines"/>: how many lines the text pasted with it has, 0 when there is
/// none. A turn without a question is Clipper's own: a draft that was waiting. <see cref="Images"/>: the images asked with it, in order (D292).</summary>
public sealed record AssistantTurnDto(Guid Id, Guid? ProjectId, string? ProjectName, string Question, AssistantTurnState State, DateTimeOffset AskedUtc,
    IReadOnlyList<AssistantBlockDto> Blocks, string? ErrorReason = null, AssistantPlaceDto? Go = null, string Language = Languages.English, int PastedLines = 0,
    IReadOnlyList<AssistantImageDto>? Images = null);

/// <summary>The text pasted with a question, to read it again («Ver»).</summary>
public sealed record AssistantPastedDto(string Text);

public sealed record AssistantConversationDto(Guid Id, IReadOnlyList<AssistantTurnDto> Turns);

/// <summary>The assistant before any question: its permission, the ones the active model can have, and the model, or why it cannot be asked
/// ("noModels", "llmUnsupported", "llmMemory", "llmFailed"). M6.2: the internet's permission apart (D272), and the ones the active model can have. <see cref="Images"/>: whether
/// and how many images go with a question (D292).</summary>
public sealed record AssistantDto(string Mode, IReadOnlyList<string> Modes, string? Model, string? Blocked, int QuestionMaxChars, int PastedMaxChars,
    string Internet = AssistantModes.Off, IReadOnlyList<string>? InternetModes = null, AssistantImagesDto? Images = null);

/// <summary>A question, with where I am: the project shown, the page (<see cref="AssistantPages"/>) and the clip open in the Library. <see cref="Browser"/> is the
/// Host's own word: whether it came from a tab. <see cref="Pasted"/> is a longer text that goes with the question, apart from it (197 A); <see cref="PastedOf"/> takes the one of an
/// earlier question, which is asked again. <see cref="Images"/>: the images sent before it (<c>POST …/images</c>), in the order the panel shows them (D292).</summary>
public sealed record AssistantAskRequest(string Question, Guid? ProjectId = null, string? Page = null, string? ClipId = null, bool Browser = false, string? Pasted = null, Guid? PastedOf = null,
    IReadOnlyList<Guid>? Images = null);

public sealed record AssistantModeRequest(string Mode);

/// <summary>A step left marked, and the clips (or phrases) or the files left marked on it (null for all of them, or when it lists none). M9.5 (256 C): <see cref="Text"/> is a category's text as its
/// boxes were left.</summary>
public sealed record AssistantMarkDto(Guid Step, IReadOnlyList<string>? Clips = null, IReadOnlyList<Guid>? Files = null, CategoryTextDto? Text = null);

/// <summary>A card's button: the steps left marked, each with its own clips; null for the whole card. <see cref="Other"/>: its second button (258).</summary>
public sealed record AssistantRunRequest(IReadOnlyList<AssistantMarkDto>? Steps = null, bool Other = false);
