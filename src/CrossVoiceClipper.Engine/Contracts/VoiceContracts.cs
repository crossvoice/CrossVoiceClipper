namespace CrossVoiceClipper.Engine.Contracts;

/// <summary>Where one file is in its preparation (S4, D87 point 1): transcription and a voice
/// fingerprint per phrase, once its acquisition is done.</summary>
public enum PreparationState
{
    /// <summary>Not ready for preparation yet: still downloading, copying or detecting its language.</summary>
    NotReady,
    /// <summary>Waiting for the audio models to be installed.</summary>
    WaitingForModels,
    Queued,
    Transcribing,
    /// <summary>Taking the voice fingerprints and grouping the voices.</summary>
    AnalyzingVoices,
    /// <summary>S5: finding the special sounds (D96).</summary>
    DetectingSounds,
    Prepared,
    Failed,
}

/// <summary>What the user confirmed about a phrase (D87 point 4).</summary>
public enum PhraseLabelKind
{
    /// <summary>The phrase is this character's: a reference.</summary>
    Voice,
    /// <summary>«No es de la lista»: someone who is not a character; it teaches what not to confuse.</summary>
    Other,
    /// <summary>«Varias voces o no se entiende» (also «No está claro», D91): it counts for nobody.</summary>
    Mixed,
    /// <summary>«Es X, con ruido» (D92): the character's phrase, not a reference, marked noisy for extraction.</summary>
    Noisy,
}

/// <summary>A character's state in the Voices tab.</summary>
public enum VoiceState
{
    /// <summary>No references and no answered source yet.</summary>
    NoReferences,
    /// <summary>Fewer than <see cref="ProjectVoicesDto.MinReferences"/> references: not recognized yet.</summary>
    NeedsMore,
    /// <summary>Recognized from its references.</summary>
    Recognized,
    /// <summary>No references, but whole sources are attributed to it by the user (D85).</summary>
    AnsweredOnly,
}

/// <summary>D314: whether a character needs more answers, for the notice in Voces. From <see cref="Settled"/> on, it has enough.</summary>
public enum VoiceEnough
{
    /// <summary>Fewer references than recognizing it needs.</summary>
    Missing,
    /// <summary>Recognized, with fewer references than <see cref="VoicesEnoughDto.References"/>.</summary>
    More,
    /// <summary>With those references, while my last answers still change what is recognized.</summary>
    Almost,
    /// <summary>Enough: my last answers hardly changed what is recognized, once. It stays so whatever the next ones change.</summary>
    Settled,
    /// <summary>Enough: with this many references, a few more hardly change it, whatever the last ones did.</summary>
    Many,
    /// <summary>Enough: no suggestion is left to answer.</summary>
    NothingLeft,
}

/// <summary>D314: the characters' answers together, and the numbers the notice tells. A character needs at least <c>References</c>, and then
/// its meter at <c>Settled</c> or <c>Many</c> references; <c>Apart</c> is how many of each of two characters tell them apart (D234).
/// <c>Ready</c> is how many characters need no more (a whole source of theirs counts); <c>Next</c> the one more answers help most, if any;
/// <c>Total</c> what all of them recognize, once none needs more.</summary>
public sealed record VoicesEnoughDto(int References, double Settled, int Many, int Apart, int Ready, Guid? Next, VoiceCountDto? Total);

/// <summary>A character's strictness: the values in use and whether Clipper sets them from the answers
/// (D91) or the user fixed them by hand.</summary>
public sealed record VoiceStrictnessDto(double MinSimilarity, double Margin, bool Automatic);

public sealed record VoiceDto(
    Guid Id,
    string Name,
    int References,
    VoiceState State,
    VoiceStrictnessDto Strictness,
    // Sources attributed to it with «Sí, todo es de X» (D85).
    int AnsweredSources,
    // The share decided of what looks like it (D91), 0–1; null while it is not recognized.
    double? Security = null,
    // How little the last answers changed (D93), 0–1: the share of its phrases they left as they were; null while learning.
    double? Learning = null,
    // D307: its suggestions are looked for near the places where its name is said.
    bool SearchesName = false,
    // D314: whether it needs more answers.
    VoiceEnough Enough = VoiceEnough.Missing,
    // D314: the bar, 0–1: how far its answers are from enough. Answering never takes it down; null while it is not recognized.
    double? Progress = null);

/// <summary>One phrase as the Voices tab shows it: its text, where it is, and how to play it (the
/// project's audio copy between its start and end; no audio file is written, D87 point 12).</summary>
public sealed record PhraseDto(
    string Id,
    Guid ItemId,
    string ItemName,
    Guid SourceId,
    string SourceName,
    long StartMs,
    long EndMs,
    string Text,
    string? AudioPath,
    PhraseLabelKind? Label,
    Guid? VoiceId,
    // For a suggestion: how much it resembles the character, 0–1.
    double? Similarity = null,
    // For a suggestion: already attributed to the character, shown to catch a voice that slipped in (D90).
    bool Attributed = false,
    // What is played (D94): a little before and after the phrase, never into its neighbours.
    long? PlayStartMs = null,
    long? PlayEndMs = null,
    // D307: for a suggestion found near the character's name, the phrase that says it.
    NameSaidDto? Named = null);

/// <summary>D307: why a phrase is suggested near a character's name: the phrase that says it (<c>Start</c> and <c>Length</c> are the name's
/// place in its text), and in how many files and moments a voice like the suggested one comes back near the name; 0 when it does not.</summary>
public sealed record NameSaidDto(string PhraseId, string Text, long StartMs, long EndMs, int Start, int Length, int Items, int Moments);

/// <summary>D307: «Buscar donde dicen su nombre» on a character. <c>On</c> by itself until its voice is recognized; <c>ByHand</c> when I
/// chose it. <c>Names</c> are those looked for, <c>OwnNames</c> when they come from the character's name; the phrases that say them, and in
/// how many files (0 while it is off).</summary>
public sealed record VoiceNamedDto(bool On, bool ByHand, IReadOnlyList<string> Names, bool OwnNames, int Mentions, int Items);

/// <summary>The single-voice question for one file (D85).</summary>
public sealed record SingleVoiceQuestionDto(
    Guid ItemId,
    string ItemName,
    Guid SourceId,
    string SourceName,
    SourceKind SourceKind,
    IReadOnlyList<PhraseDto> Samples,
    // A character whose references resemble the voice; null to propose a new one.
    Guid? SuggestedVoiceId);

/// <summary>A file attributed whole to a character (D85), which «Cambiar la respuesta» undoes.</summary>
public sealed record AnsweredItemDto(Guid ItemId, string ItemName, Guid SourceId, string SourceName, Guid VoiceId);

/// <summary>Everything the Voices tab shows (screen 51 A).</summary>
public sealed record ProjectVoicesDto(
    Guid ProjectId,
    IReadOnlyList<VoiceDto> Voices,
    // «Muestras por asignar»: varied samples of the prepared files, assigned ones included.
    IReadOnlyList<PhraseDto> Pool,
    int PoolAssigned,
    // Samples that «Otras 10» can still bring.
    int PoolMore,
    // Files whose samples the pool shows.
    int PoolItems,
    IReadOnlyList<SingleVoiceQuestionDto> Questions,
    IReadOnlyList<AnsweredItemDto> Answered,
    int ItemsPrepared,
    int ItemsTotal,
    // Files queued or being prepared right now.
    int ItemsPreparing,
    bool ModelsReady,
    int MinReferences,
    // The file being prepared again because the audio engine closed during its first attempt (sheet case 3).
    string? RestartedItem = null,
    // D278: voices I said «No» to several times, offered as possible new characters.
    IReadOnlyList<NewVoiceDto>? NewVoices = null,
    // D314: when to stop confirming.
    VoicesEnoughDto? Enough = null);

/// <summary>D278: a voice I said «No» to at least three times, in at least two files, offered once as a possible new character.
/// <c>Id</c> names it while its first «No» stays one of it; <c>PhraseIds</c> are all its «No» answers; <c>Phrases</c> the few to listen to,
/// the most typical first; <c>NotOf</c> the characters on whose suggestions some of those «No» were given; <c>Listed</c> how many were
/// «No es de la lista» in «Muestras por asignar».</summary>
public sealed record NewVoiceDto(Guid Id, IReadOnlyList<string> PhraseIds, int Items, IReadOnlyList<PhraseDto> Phrases, IReadOnlyList<Guid> NotOf, int Listed);

/// <summary>How much of the project a strictness recognizes for one character (D87 point 8).</summary>
public sealed record VoiceCountDto(int Phrases, long SpeechMs, int Items, int Doubtful);

/// <summary>A character's detail: its references, suggestions that look like it, and its count.</summary>
public sealed record VoiceDetailDto(Guid ProjectId, VoiceDto Voice, IReadOnlyList<PhraseDto> References, IReadOnlyList<PhraseDto> Suggestions, VoiceCountDto Count,
    VoiceNamedDto? Named = null);

/// <summary>What a file sounds like after preparation, for the Sources tab (53 A): the characters heard
/// in it, most heard first, and the speech no character recognizes. <c>AskForVoices</c>: that speech is
/// worth showing (a single-voice question, or more than a quarter of it once a character is recognized).</summary>
public sealed record ItemVoicesDto(IReadOnlyList<string> Characters, long SpeechMs, long UnrecognizedMs, bool AskForVoices);

public sealed record VoiceCreateRequest(string Name);
public sealed record VoiceNameRequest(string Name);
/// <summary>Null values follow Settings again.</summary>
/// <summary>Fixed values for a character («Fijarla a mano», D91); both null go back to the automatic strictness.</summary>
public sealed record VoiceStrictnessRequest(double? MinSimilarity, double? Margin);
/// <summary>D307: «Buscar donde dicen su nombre» turned on or off, and the names looked for; null leaves each as it is, and no names go
/// back to the character's own.</summary>
public sealed record VoiceNamedRequest(bool? On, IReadOnlyList<string>? Names);
/// <summary>A phrase's answer: a character (by id or a new name), «No es de la lista» (with the character whose
/// suggestion it was, D90), «Varias voces», «Es X, con ruido» (with its character, D92), or no kind to
/// remove it.</summary>
public sealed record PhraseLabelRequest(PhraseLabelKind? Kind, Guid? VoiceId, string? NewVoiceName);
/// <summary>«Sí, todo es de X» (D85), with an existing character or a new name; both null remove the answer.</summary>
public sealed record SourceAnswerRequest(Guid? VoiceId, string? NewVoiceName);
/// <summary>D278: a possible new character named (a new name, or an existing character): its «No» answers become its references.</summary>
public sealed record NewVoiceNameRequest(IReadOnlyList<string> PhraseIds, Guid? VoiceId, string? NewVoiceName);
/// <summary>D278: «No me interesa» on a possible new character: those «No» answers are not offered again.</summary>
public sealed record NewVoiceSetAsideRequest(IReadOnlyList<string> PhraseIds);

/// <summary>N2 (163 A): «Vídeo del momento», a phrase from <see cref="MomentRules.ContextMs"/> before to as much after, cut from the
/// original file into a small MP4 the Voices tab plays. <c>VideoPath</c> is that MP4 on this PC; the web client plays it from the Host's
/// route instead. <c>OriginalPath</c> is what «Abrir en mi reproductor» opens.</summary>
public sealed record MomentVideoDto(
    Guid ItemId,
    string ItemName,
    long WindowStartMs,
    long WindowEndMs,
    long PhraseStartMs,
    long PhraseEndMs,
    string VideoPath,
    string OriginalPath);

/// <summary>N2 (164 A): «Otras frases de este momento», every phrase of the file that overlaps the moment's window, in time order, with
/// its current answer (<see cref="PhraseDto.Label"/>), the sample's own phrase included. An answer to one is a label like a sample's.</summary>
public sealed record MomentPhrasesDto(Guid ItemId, long WindowStartMs, long WindowEndMs, IReadOnlyList<PhraseDto> Phrases);

/// <summary>The rules of «Vídeo del momento» (163 A).</summary>
public static class MomentRules
{
    /// <summary>How much is shown before and after the phrase.</summary>
    public const long ContextMs = 3000;
    /// <summary>The longest phrase a moment is cut for: longer requests are refused.</summary>
    public const long MaxPhraseMs = 60_000;
    /// <summary>The quiet kept before the first phrase of a moment and after its last one, never into another phrase.</summary>
    public const long EdgeMarginMs = 150;
    /// <summary>How far past <see cref="ContextMs"/> a moment's edge moves out to take in a whole phrase.</summary>
    public const long MaxSnapMs = 6000;
}
