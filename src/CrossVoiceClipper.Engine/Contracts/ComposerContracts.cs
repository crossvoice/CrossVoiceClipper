namespace CrossVoiceClipper.Engine.Contracts;

/// <summary>How a composed clip was made (N2, D212): by the automatic pass after extraction, from a request in the Compositor, or from
/// a line typed there.</summary>
public enum ComposedOrigin
{
    Pass,
    Request,
    Typed,
}

/// <summary>Another place the same words were cut from (156 A's «toma k de n», the editor's «Recambios»), with how clean it is, 0–100:
/// takes come cleanest first.</summary>
public sealed record ComposedTakeDto(Guid ItemId, string ItemName, long StartMs, long EndMs, string Context, int Clean = 0);

/// <summary>A piece of a composed line: the file and edges it is cut from, its words, the phrase they come from, and its takes
/// (<see cref="Take"/> is this one's index in <see cref="Takes"/>). <see cref="SourceRemoved"/> when its file is gone: the clip keeps its
/// master, the piece cannot be cut again.</summary>
public sealed record ComposedPieceDto(Guid ItemId, string ItemName, string SourceName, long StartMs, long EndMs, string Text, string Context,
    bool SourceRemoved, int Take, IReadOnlyList<ComposedTakeDto> Takes,
    // D220: the run's words as compared, sent back with its edges so a dragged edge never resolves to another run of the same file.
    string Key = "",
    // D317: how the second piece of a line joined inside a scene follows the first, "pause" or "word" (they share a word). Such a line has no
    // other takes nor edges to drag: its two pieces are one take of the scene. Null in every other piece.
    string? Join = null);

/// <summary>A line made of runs of a character's words: its text, its key (its words as compared), its pieces and the words no
/// cuttable run says (a typed line), which keep it from being montaged.</summary>
public sealed record ComposedLineDto(string Text, string Key, IReadOnlyList<ComposedPieceDto> Pieces, IReadOnlyList<string> Missing,
    // D222: a Compositor proposal's review, 0 to 10, and its reason; LowScore when none reached the bar and the best are shown anyway.
    int? Score = null, string? Review = null, bool LowScore = false,
    // D233 (169 A): for a typed line, the usable runs that hold a missing word, at most three per word.
    IReadOnlyList<ComposedSwapDto>? Swaps = null);

/// <summary>D233 (169 A): a cuttable run that holds a word the line misses. <see cref="Text"/> is the run as said, with its best take for ▶;
/// «Usar» makes the line <see cref="Line"/>: the run's text in place of <see cref="Replaces"/>, the longest stretch of the line's words around
/// the missing one that the run says in a row.</summary>
public sealed record ComposedSwapDto(string Missing, string Text, string Key, Guid ItemId, long StartMs, long EndMs, string Replaces, string Line);

/// <summary>A character in the Compositor: its words and cuttable runs. D233: <see cref="Version"/> changes when its inventory does, so a
/// client reads the inventory again only then.</summary>
public sealed record ComposerCharacterDto(Guid VoiceId, string Name, int Words, int Runs, string Version = "");

/// <summary>The Compositor tab (157 C): the project's characters with an inventory, the active language model, why the model cannot
/// be asked ("noModels", "llmUnsupported", "llmMemory", "llmFailed" or null) and whether the first-use notice was seen.</summary>
public sealed record ComposerDto(Guid ProjectId, IReadOnlyList<ComposerCharacterDto> Characters, string? Model, string? Blocked, bool NoticeSeen);

public sealed record InventoryWordDto(string Text, int Count, bool Cuttable);

/// <summary>D233 (169 A): a cuttable run as the inventory's «Frases» tab lists it: its words as said, as compared, and its best take for ▶.</summary>
public sealed record InventoryRunDto(string Text, string Key, Guid ItemId, long StartMs, long EndMs,
    // D319: set when it is several parts of one scene joined; its edges are then its first piece's.
    InventoryJoinDto? Join = null);

/// <summary>D319: a row of the inventory joined inside one scene: where it is joined, one place between each piece and the next (D320), how long it lasts, and
/// its pieces, which are played and sent back together.</summary>
public sealed record InventoryJoinDto(IReadOnlyList<JoinPlaceDto> Places, long DurationMs, IReadOnlyList<ComposedPieceRef> Pieces);

/// <summary>One join (<see cref="SceneJoinKinds"/>), with the word both sentences share when it is inside one.</summary>
public sealed record JoinPlaceDto(string Kind, string? Word);

/// <summary>A character's inventory (157 C's right panel): every word it said in phrases recognized as its own with a sure voice,
/// each marked cuttable when a run between pauses holds it. D233 (169 A): its cuttable runs (shortest first), how many of them are a
/// whole phrase, and the inventory's <see cref="ComposerCharacterDto.Version"/>.</summary>
/// <summary>D242: the kinds the Compositor groups a character's loose words by.</summary>
public static class WordKinds
{
    public const string Noun = "noun";
    public const string Verb = "verb";
    public const string Adjective = "adjective";
    public const string Pronoun = "pronoun";
    public const string Other = "other";
    public static readonly IReadOnlyList<string> All = [Noun, Verb, Adjective, Pronoun, Other];
}

/// <summary>D242: each cuttable word of a character's inventory (as <see cref="InventoryWordDto.Text"/>) with its kind; <see cref="Tagged"/>
/// is false when the model could not be asked (none active, or the project extracting), and the words not tagged yet are «other».</summary>
public sealed record WordKindsDto(Guid VoiceId, IReadOnlyDictionary<string, string> Kinds, bool Tagged);

public sealed record InventoryDto(Guid VoiceId, string Name, IReadOnlyList<InventoryWordDto> Words, int Runs,
    int Whole = 0, IReadOnlyList<InventoryRunDto>? Phrases = null, string Version = "",
    // D319: how many of Phrases are joined inside a scene; Runs and Whole do not count them.
    int Joined = 0);

/// <summary>«Proponer»: what the character should say; the lines already shown are left out of the next proposals.</summary>
public sealed record ComposerProposeRequest(Guid VoiceId, string Request, IReadOnlyList<string>? Exclude);

/// <summary>The lines «Proponer» found; <see cref="Cancelled"/> when «Cancelar» in the project banner ended the request, with none.</summary>
public sealed record ComposerProposalsDto(Guid VoiceId, string Model, IReadOnlyList<ComposedLineDto> Proposals, bool Cancelled = false);

/// <summary>«Escribir yo la frase»: a typed line, covered with the fewest runs the character said between pauses.</summary>
public sealed record ComposerLineRequest(Guid VoiceId, string Text);

/// <summary>A piece as a client sends it back: one of the character's cuttable runs, by file and edges.</summary>
public sealed record ComposedPieceRef(Guid ItemId, long StartMs, long EndMs, string? Key = null);

/// <summary>A line to listen to or to send to the Library (pending, without a category).</summary>
public sealed record ComposerMontageRequest(Guid VoiceId, IReadOnlyList<ComposedPieceRef> Pieces, ComposedOrigin Origin, string? Model);

/// <summary>Other takes for a stored composed clip's pieces (156 A).</summary>
public sealed record ComposedPiecesRequest(IReadOnlyList<ComposedPieceRef> Pieces);

/// <summary>Where the automatic pass is (155 A).</summary>
public enum CompositionStage
{
    /// <summary>Waiting for the files to be extracted, or nothing to compose.</summary>
    Waiting,
    Inventory,
    Proposing,
    Montaging,
    Storing,
    /// <summary>Every character's scenes were looked at, with the phrases and the categories as they are.</summary>
    Done,
    /// <summary>The queue is paused with lines still to compose: nothing moves until «Reanudar» (my check of `n2.8`).</summary>
    Paused,
}

/// <summary>A character's row in 155 A's «Composición por personaje»: its words, cuttable runs and composed lines; <see cref="Target"/>
/// is the most it can reach (Ajustes' lines per category times the active categories), not shown as a goal.</summary>
public sealed record CompositionCharacterDto(Guid VoiceId, string Name, int Words, int Runs, int Composed, int Target,
    // D225: this character's pending lines of the pass, which «Volver a componer» for it replaces.
    int PendingPass = 0);

/// <summary>The automatic pass (155 A): on for this project or not, its stage while it runs, the character being composed and the
/// composed lines of every character against the target.</summary>
public sealed record CompositionDto(bool Enabled, CompositionStage Stage, int? Percent, string? VoiceName, int Composed, int Target, string? Model,
    IReadOnlyList<CompositionCharacterDto> Characters,
    // D217: the automatic pass's pending lines, which «Volver a componer» replaces.
    int PendingPass = 0,
    // Ajustes' «Frases por categoría» (D219), shown in the box's note.
    int PerCategory = ProcessingLimits.DefaultCompositionPerCategory);

/// <summary>The project's override of automatic composition: null follows Ajustes (D212, like noise reduction, D14).</summary>
public sealed record ProjectCompositionRequest(bool? Composition);

/// <summary>D317: how two parts of one scene are joined, as it is kept on the second of the two pieces.</summary>
public static class SceneJoinKinds
{
    /// <summary>Two whole sentences with the character's own pause between them.</summary>
    public const string Pause = "pause";
    /// <summary>The line changes from one sentence to the other inside a word both have.</summary>
    public const string Word = "word";
}

/// <summary>What happened to a line the model wrote (D219): used, or why it was left out.</summary>
public static class ComposeOutcomes
{
    public const string Used = "used";
    /// <summary>One run alone: a line the character said, not a new one.</summary>
    public const string OnePiece = "onePiece";
    /// <summary>A word no cuttable run says.</summary>
    public const string Missing = "missing";
    public const string TooManyPieces = "tooManyPieces";
    /// <summary>The same piece twice in the line, or one piece's words inside another's.</summary>
    public const string RepeatedPiece = "repeatedPiece";
    /// <summary>Not a line: what the model meant the next line to say, in its own words (a request's plan).</summary>
    public const string Idea = "idea";
    /// <summary>The model's review found it does not make sense or does not do what was asked (a request).</summary>
    public const string LowScore = "lowScore";
    public const string SingleWords = "singleWords";
    /// <summary>Composed, rejected or removed before, or already in this answer.</summary>
    public const string Proposed = "proposed";
    public const string TooLong = "tooLong";
    /// <summary>Nearly the same as another line of the same character and category.</summary>
    public const string NearRepeat = "nearRepeat";
    /// <summary>Usable, but the pair already had the lines it needed from this answer.</summary>
    public const string NotNeeded = "notNeeded";
    /// <summary>D317: the model finds that a line joined from two sentences of a scene reads as one.</summary>
    public const string Reads = "reads";
    /// <summary>D317: the category the model gave it, the entry's one.</summary>
    public const string Fits = "fits";
    /// <summary>D317: it reads well, but it is of none of the project's categories.</summary>
    public const string NoCategory = "noCategory";
    /// <summary>D319: made, listened to again and kept in the Compositor's inventory, with no place in the Library.</summary>
    public const string Inventory = "inventory";
    /// <summary>D317: a part was said over so much noise that cleaning it makes the voice robotic.</summary>
    public const string Noisy = "noisy";
    /// <summary>D317: its two parts do not run into each other: the join would be heard.</summary>
    public const string Join = "join";
    /// <summary>D317: listened to again once made, it does not say its words.</summary>
    public const string Heard = "heard";
}

/// <summary>A line the model wrote and what happened to it.</summary>
public sealed record ComposerLogLineDto(string Line, string Outcome,
    // D220: the model's own review of a requested line, 0 to 10, and its reason; null when it was not reviewed.
    int? Score = null, string? Review = null,
    // D232: the part the review says fails most: «situation», «escalation», «turn», «sense» or «none»; null for the short prompt's review.
    string? Part = null);

/// <summary>One request to the model (the «Modelo local» box of «Frases compuestas», D219): for the pass its character and category, for
/// the Compositor its character and request, the model and every line it wrote.</summary>
public sealed record ComposerLogEntryDto(int Sequence, DateTimeOffset Utc, string VoiceName, string? CategoryName, string? Request, string Model,
    IReadOnlyList<ComposerLogLineDto> Lines);

/// <summary>The composer's latest requests in this session, newest last; <see cref="Trimmed"/> when older ones were dropped.</summary>
public sealed record ComposerConsoleDto(Guid ProjectId, bool Trimmed, IReadOnlyList<ComposerLogEntryDto> Entries);

/// <summary>What a running Compositor request is doing (D229): the model writes a round of lines, then reviews the usable ones. D232: the
/// grounded composer first prepares a character's material once, then writes the round's ideas and builds the lines from them.</summary>
public static class ComposerStages
{
    public const string Writing = "writing";
    public const string Preparing = "preparing";
    public const string Ideas = "ideas";
    public const string Lines = "lines";
    public const string Reviewing = "reviewing";
}

/// <summary>One round of a running Compositor request (D229): how many lines it asked for and what the model gave so far, each with its
/// outcome; a usable line not reviewed yet is <see cref="ComposeOutcomes.Used"/> without a score.</summary>
public sealed record ComposerRoundDto(int Round, int Asked, IReadOnlyList<ComposerLogLineDto> Lines);

/// <summary>D229: the project's running Compositor request, as its live console shows it: the round (1-based) of <see cref="Rounds"/>, the
/// stage, how many lines reached the review's bar of the <see cref="Wanted"/> ones, and each round's lines so far. Not
/// <see cref="Running"/> when no request runs. <see cref="ReviewMin"/> is the review's bar: a line scored under it is shown as low.
/// <see cref="Paused"/> while «Pausar» in the project banner holds it: the model is not working and the step it cut runs again on «Reanudar».</summary>
public sealed record ComposerProgressDto(Guid ProjectId, bool Running, Guid? VoiceId = null, string? VoiceName = null, string? Request = null,
    string? Model = null, string? Stage = null, int Round = 0, int Rounds = 0, DateTimeOffset? StartedUtc = null, int Wanted = 0, int Good = 0,
    int ReviewMin = 0, IReadOnlyList<ComposerRoundDto>? RoundLog = null, bool Paused = false);
