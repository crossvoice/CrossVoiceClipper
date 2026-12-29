using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>N2: a montage the Host returned whole (48 kHz mono 16-bit, at most 30 s), played from memory.</summary>
public static class ComposedAudio
{
    const int BytesPerMs = PcmPlayer.Rate * 2 / 1000;

    public static void Play(PcmPlayer player, byte[] pcm) =>
        player.Play((start, length, _) => Task.FromResult(Slice(pcm, start, length)), 0, pcm.Length / BytesPerMs);

    /// <summary>The samples of (start, length) in milliseconds of a piece held whole; empty past its end.</summary>
    public static byte[] Slice(byte[] pcm, long startMs, long lengthMs)
    {
        var from = (int)Math.Clamp(startMs * BytesPerMs, 0, pcm.Length);
        var to = (int)Math.Clamp((startMs + lengthMs) * BytesPerMs, from, pcm.Length);
        return pcm[from..to];
    }
}

/// <summary>A piece of a line in the underlined text of a proposal (157 C): blue and teal alternate.</summary>
public sealed record LinePart(string Text, bool IsTeal);

/// <summary>Who holds a line's pieces: the Library changes a stored clip's take on the Host, the Compositor's editor only locally.</summary>
public interface IPieceOwner
{
    void ChangeTake(PieceRow row, int take);
    void PlayPiece(PieceRow row);
    bool IsPiecePlaying(PieceRow row);
    bool PiecesBusy { get; }
    /// <summary>The Compositor's editor offers «Recambios»: a piece's takes to listen to and swap in («like Lego»).</summary>
    bool ShowsReplacements { get; }
    void PlayTake(PieceRow row, int take);
    /// <summary>D219: an edge of the piece was moved by hand (162 C: once per drag, when it ends).</summary>
    void EdgesChanged(PieceRow row);
    /// <summary>162 C: the source audio of a piece's file for its waveform (48 kHz mono 16-bit PCM); shorter when the file ends first.</summary>
    Task<byte[]> SourceAudioAsync(Guid itemId, long startMs, long lengthMs);
    bool IsTakePlaying(PieceRow row, int take);
}

/// <summary>One take of a piece under «Recambios» (158 A, «like Lego»): where it was cut, how clean, ▶ and «Usar».</summary>
public sealed class TakeRow : ObservableObject
{
    readonly PieceRow _piece;

    public TakeRow(PieceRow piece, int index, ComposedTakeDto take)
    {
        _piece = piece;
        Index = index;
        Take = take;
        PlayCommand = new RelayCommand(() => piece.Owner.PlayTake(piece, index));
        UseCommand = new RelayCommand(() => piece.Owner.ChangeTake(piece, index), () => !IsInUse && !piece.Owner.PiecesBusy);
    }

    public int Index { get; }
    public ComposedTakeDto Take { get; }
    public string Source => Loc.Format("Clips.Composed.PieceSource", ("item", Take.ItemName), ("time", SourceText.Clock(Take.StartMs)), ("context", Take.Context));
    public string CleanText => Loc.Format("Clips.Composed.Clean", ("clean", Take.Clean));
    public bool IsInUse => _piece.Take == Index;
    public bool NotInUse => !IsInUse;
    public ICommand PlayCommand { get; }
    public ICommand UseCommand { get; }
    public bool IsPlaying => _piece.Owner.IsTakePlaying(_piece, Index);
    public Geometry PlayIcon => IsPlaying ? Icons.Stop : Icons.Play;
    public string PlayTooltip => Loc.Text(IsPlaying ? "Voices.Stop" : "Clips.Composed.PlayPiece");
    public void Refresh() => Raise(string.Empty);
}

/// <summary>A piece of a composed line (156 A, 158 A): its number (blue and teal alternate), its words, where they were cut from,
/// «‹ toma k de n ›» and ▶ for the piece alone.</summary>
public sealed class PieceRow : ObservableObject
{
    readonly IPieceOwner _owner;
    int _take;

    public PieceRow(IPieceOwner owner, int index, ComposedPieceDto piece, bool scene = false)
    {
        _owner = owner;
        IsScene = scene;
        Index = index;
        Piece = piece;
        _take = Math.Clamp(piece.Take, 0, Math.Max(0, piece.Takes.Count - 1));
        // The stored piece's edges, which may have been moved by hand from its take's own.
        _start = piece.StartMs;
        _end = piece.EndMs;
        PreviousTakeCommand = new RelayCommand(() => _owner.ChangeTake(this, _take - 1), () => _take > 0 && !_owner.PiecesBusy);
        NextTakeCommand = new RelayCommand(() => _owner.ChangeTake(this, _take + 1), () => _take + 1 < Piece.Takes.Count && !_owner.PiecesBusy);
        PlayCommand = new RelayCommand(() => _owner.PlayPiece(this));
        ToggleReplacementsCommand = new RelayCommand(() => ShowReplacements = !ShowReplacements);
        ToggleEdgesCommand = new RelayCommand(() => ShowEdges = !ShowEdges);
        CommitEdgesCommand = new RelayCommand(CommitEdges);
        ResetEdgesCommand = new RelayCommand(ResetEdges, () => EdgesMoved && !_owner.PiecesBusy);
        Takes = piece.Takes.Select((take, i) => new TakeRow(this, i, take)).ToList();
        _committed = (_start, _end);
        UpdateView();
    }

    bool _replacements;
    bool _edges;
    long _start;
    long _end;
    (long Start, long End) _committed;
    bool _context;
    long _viewStart;
    long _viewEnd;
    long? _fileEnd;
    IReadOnlyList<float>? _peaks;

    // D219: edges by hand, at most 500 ms from the take's own edges, and a piece of at least 80 ms.
    public const long EdgeReachMs = 500;
    public const long MinPieceMs = 80;

    public ICommand ToggleEdgesCommand { get; }
    /// <summary>162 C: a drag of an edge ended; the line is montaged again once.</summary>
    public ICommand CommitEdgesCommand { get; }
    /// <summary>«Restablecer»: back to the take's own edges.</summary>
    public ICommand ResetEdgesCommand { get; }

    /// <summary>«Bordes» open under the row; the waveform is read when they open.</summary>
    public bool ShowEdges
    {
        get => _edges;
        set
        {
            if (Set(ref _edges, value) && value) _ = LoadPeaksAsync();
        }
    }

    public string EdgeStartText => Loc.Format("Clips.Composed.EdgeStart", ("ms", EdgeTime(_start)));
    public string EdgeEndText => Loc.Format("Clips.Composed.EdgeEnd", ("ms", EdgeTime(_end)));
    static string EdgeTime(long ms) => SourceText.Clock(ms) + "." + (Math.Max(0, ms) % 1000).ToString("000", System.Globalization.CultureInfo.InvariantCulture);

    (long Start, long End) TakeEdges => Current is { } take ? (take.StartMs, take.EndMs) : (Piece.StartMs, Piece.EndMs);
    public bool EdgesMoved => (_start, _end) != TakeEdges;
    Guid SourceItem => Current?.ItemId ?? Piece.ItemId;

    // ------------------------------------------------------------------ the edges' waveform (162 C, as the Library's clip editor)

    /// <summary>«Clip»: the take and the piece as it is now; «Con contexto»: the take with the 500 ms each edge can reach.</summary>
    public bool IsClipView
    {
        get => !_context;
        set { if (value) SetContext(false); }
    }

    public bool IsContextView
    {
        get => _context;
        set { if (value) SetContext(true); }
    }

    void SetContext(bool context)
    {
        if (_context == context) return;
        _context = context;
        UpdateView();
    }

    /// <summary>What the waveform shows, in the file's milliseconds. It is fixed while an edge is dragged and set again when the drag
    /// ends, so the waveform does not rescale under the mouse.</summary>
    void UpdateView()
    {
        var (ts, te) = TakeEdges;
        var (start, end) = _context ? (Math.Max(0, ts - EdgeReachMs), te + EdgeReachMs) : (Math.Min(ts, _start), Math.Max(te, _end));
        if (_fileEnd is { } fileEnd) end = Math.Max(start + 1, Math.Min(end, fileEnd));
        if ((start, end) == (_viewStart, _viewEnd)) return;
        (_viewStart, _viewEnd) = (start, end);
        _peaks = null;
        foreach (var name in new[] { nameof(Peaks), nameof(ViewDuration), nameof(RangeStart), nameof(RangeEnd), nameof(OriginalStart), nameof(OriginalEnd),
                     nameof(IsClipView), nameof(IsContextView) })
            Raise(name);
        if (_edges) _ = LoadPeaksAsync();
    }

    public IReadOnlyList<float>? Peaks => _peaks;

    long _playedMs = -1;

    /// <summary>The playhead of ▶ or «Escuchar» on the edges' waveform: the piece's start in the window plus what was heard; -1 hides it.
    /// A click on the waveform does not move it.</summary>
    public long PlayPosition
    {
        get => _playedMs < 0 ? -1 : Math.Min(_end, _start + _playedMs) - _viewStart;
        set => Raise();
    }

    /// <summary>Its owner's playhead timer: how much of the piece was heard.</summary>
    public void Playhead(long heardMs)
    {
        _playedMs = Math.Max(0, heardMs);
        Raise(nameof(PlayPosition));
    }

    /// <summary>The panel's state as it was before the line was montaged again (the Library's clip comes back as a new one): open, in the
    /// same view.</summary>
    public void OpenEdges(bool context)
    {
        if (_context != context)
        {
            _context = context;
            UpdateView();
        }
        ShowEdges = true;
    }
    public long ViewDuration => Math.Max(1, _viewEnd - _viewStart);
    public long OriginalStart => TakeEdges.Start - _viewStart;
    public long OriginalEnd => TakeEdges.End - _viewStart;

    public long RangeStart
    {
        get => _start - _viewStart;
        set
        {
            if (_owner.PiecesBusy) { Raise(); return; }
            var ts = TakeEdges.Start;
            // D239: out at most 0.5 s from the take's own edge; in as far as the piece keeps 80 ms.
            var start = Math.Clamp(_viewStart + value, Math.Max(0, ts - EdgeReachMs), Math.Max(Math.Max(0, ts - EdgeReachMs), _end - MinPieceMs));
            if (start == _start) return;
            _start = start;
            RaiseEdges();
        }
    }

    public long RangeEnd
    {
        get => _end - _viewStart;
        set
        {
            if (_owner.PiecesBusy) { Raise(); return; }
            var te = TakeEdges.End;
            var end = Math.Clamp(_viewStart + value, _start + MinPieceMs, Math.Max(_start + MinPieceMs, te + EdgeReachMs));
            if (end == _end) return;
            _end = end;
            RaiseEdges();
        }
    }

    void RaiseEdges()
    {
        foreach (var name in new[] { nameof(RangeStart), nameof(RangeEnd), nameof(EdgeStartText), nameof(EdgeEndText), nameof(Ref), nameof(EdgesMoved) })
            Raise(name);
        CommandManager.InvalidateRequerySuggested();
    }

    void CommitEdges()
    {
        UpdateView();
        if ((_start, _end) == _committed) return;
        _committed = (_start, _end);
        _owner.EdgesChanged(this);
    }

    void ResetEdges()
    {
        if (_owner.PiecesBusy || !EdgesMoved) return;
        (_start, _end) = TakeEdges;
        RaiseEdges();
        CommitEdges();
    }

    // The windows read in this session, by file and edges: opening «Bordes» again, or another row on the same take, is immediate.
    static readonly Dictionary<(Guid Item, long Start, long End), (IReadOnlyList<float> Peaks, long? FileEnd)> PeaksCache = [];
    const int BytesPerMs = PcmPlayer.Rate * 2 / 1000;

    async Task LoadPeaksAsync()
    {
        var key = (SourceItem, _viewStart, _viewEnd);
        if (PeaksCache.TryGetValue(key, out var known))
        {
            ShowPeaks(key, known.Peaks, known.FileEnd);
            return;
        }
        try
        {
            // In pieces of at most 30 s, as the Library reads a copy; a shorter answer means the file ends there.
            var pcm = new List<byte>();
            long? fileEnd = null;
            for (var at = key.Item2; at < key.Item3; at += 30_000)
            {
                var length = Math.Min(30_000, key.Item3 - at);
                var part = await _owner.SourceAudioAsync(key.Item1, at, length);
                pcm.AddRange(part);
                if (part.Length < length * BytesPerMs - BytesPerMs)
                {
                    fileEnd = at + part.Length / BytesPerMs;
                    break;
                }
            }
            var peaks = LibraryViewModel.Peaks([.. pcm], (int)Math.Clamp((key.Item3 - key.Item2) / 10, 160, 4000));
            if (PeaksCache.Count > 200) PeaksCache.Clear();
            PeaksCache[key] = (peaks, fileEnd);
            ShowPeaks(key, peaks, fileEnd);
        }
        // No waveform (the file was removed): the frame stays empty; the edges and «Escuchar» still say what the Host can do.
        catch (HostApiException) { }
    }

    void ShowPeaks((Guid Item, long Start, long End) key, IReadOnlyList<float> peaks, long? fileEnd)
    {
        if (key != (SourceItem, _viewStart, _viewEnd)) return;
        if (fileEnd is { } end && end < _viewEnd)
        {
            // The file ends before what was asked: what is shown stops there (as ClipDetail.FileEnds).
            _fileEnd = end;
            UpdateView();
            return;
        }
        _peaks = peaks;
        Raise(nameof(Peaks));
    }

    public IPieceOwner Owner => _owner;
    public ComposedPieceDto Piece { get; }

    /// <summary>D317: a part of a line joined inside one scene, which is one piece of audio: no other takes, and its edges are not moved.</summary>
    public bool IsScene { get; }
    public bool HasEdges => !IsScene;

    /// <summary>«unida con una pausa», «unida dentro de «money»»: how the part joins the one before; nothing for the first one.</summary>
    public string JoinText => Piece.Join is { } join ? JoinLabel(join, Piece.Text.Trim().Split(' ')[0].TrimEnd('.', ',', ';', ':', '!', '?', '…')) : "";

    public static string JoinLabel(string kind, string? word) =>
        kind == SceneJoinKinds.Pause ? Loc.Text("Clips.Composed.JoinPause") : Loc.Format("Clips.Composed.JoinWord", ("word", word ?? ""));

    /// <summary>Whether a piece is one of a line joined inside a scene, alone or among others (D319).</summary>
    public static bool InScene(IReadOnlyList<ComposedPieceDto> pieces, int at) => pieces[at].Join is not null || at + 1 < pieces.Count && pieces[at + 1].Join is not null;
    /// <summary>The piece's takes, cleanest first (as the Host orders them).</summary>
    public IReadOnlyList<TakeRow> Takes { get; }
    public ICommand ToggleReplacementsCommand { get; }
    public bool CanReplace => _owner.ShowsReplacements && !IsScene;

    /// <summary>«Recambios» open under the row.</summary>
    public bool ShowReplacements
    {
        get => _replacements;
        set { if (Set(ref _replacements, value)) Raise(nameof(HasNoReplacements)); }
    }

    public bool HasNoReplacements => _replacements && Piece.Takes.Count <= 1;
    public bool HasClean => !IsScene && Current is not null;
    public string CleanText => Loc.Format("Clips.Composed.Clean", ("clean", Current?.Clean ?? 0));
    public int Index { get; }
    public int Number => Index + 1;
    public bool IsTeal => Index % 2 == 1;
    public int Take => _take;
    ComposedTakeDto? Current => Piece.Takes.Count > 0 ? Piece.Takes[_take] : null;

    /// <summary>The piece as the Host takes it back: the chosen take's file and edges.</summary>
    public ComposedPieceRef Ref => new(Current?.ItemId ?? Piece.ItemId, _start, _end, Piece.Key);

    public ComposedPieceRef RefOf(int take) => take >= 0 && take < Piece.Takes.Count
        ? new(Piece.Takes[take].ItemId, Piece.Takes[take].StartMs, Piece.Takes[take].EndMs, Piece.Key) : Ref;

    public string Title => Loc.Format("Voices.Quote", ("text", Piece.Text));
    public string Source => Piece.SourceRemoved && _take == Piece.Take ? Loc.Text("Clips.Composed.SourceRemoved")
        : Loc.Format("Clips.Composed.PieceSource", ("item", Current?.ItemName ?? Piece.ItemName), ("time", SourceText.Clock(Current?.StartMs ?? Piece.StartMs)),
            ("context", Current?.Context ?? Piece.Context));
    public bool HasTakes => Piece.Takes.Count > 1;
    public string TakeText => IsScene ? JoinText : HasTakes ? Loc.Format("Clips.Composed.Take", ("take", _take + 1), ("takes", Piece.Takes.Count)) : Loc.Text("Clips.Composed.OneTake");
    public ICommand PreviousTakeCommand { get; }
    public ICommand NextTakeCommand { get; }
    public ICommand PlayCommand { get; }
    public bool IsPlaying => _owner.IsPiecePlaying(this);
    public Geometry PlayIcon => IsPlaying ? Icons.Stop : Icons.Play;
    public string PlayTooltip => Loc.Text(IsPlaying ? "Voices.Stop" : "Clips.Composed.PlayPiece");

    /// <summary>The editor switches takes locally.</summary>
    public void SetTake(int take)
    {
        take = Math.Clamp(take, 0, Math.Max(0, Piece.Takes.Count - 1));
        if (take == _take) return;
        _take = take;
        // Another take starts from its own edges, on its own file's waveform.
        (_start, _end) = TakeEdges;
        _committed = (_start, _end);
        _fileEnd = null;
        UpdateView();
        Raise(string.Empty);
        foreach (var row in Takes) row.Refresh();
    }

    public void RefreshPlaying()
    {
        foreach (var row in Takes) row.Refresh();
        if (!IsPlaying) _playedMs = -1;
        Raise(nameof(IsPlaying));
        Raise(nameof(PlayIcon));
        Raise(nameof(PlayTooltip));
        Raise(nameof(PlayPosition));
    }

    public void Relocalize()
    {
        foreach (var row in Takes) row.Refresh();
        Raise(string.Empty);
    }
}

/// <summary>D242 (171 A with colours): a section of «Palabras»: its kind's name, how many words and its colour; no title when the kinds are not
/// known yet.</summary>
public sealed class WordGroup(string? kind, IReadOnlyList<InventoryWord> words) : ObservableObject(followLanguage: true)
{
    public const string Fluent = "fluent";
    public string? Kind => kind;
    public IReadOnlyList<InventoryWord> Words => words;
    public bool HasTitle => kind is not null;
    public string Title => kind is null ? "" : Loc.Text("Composer.Kinds." + kind);
    public string CountText => words.Count.ToString("N0", Loc.Instance.Culture);
    public Brush TitleBrush => InventoryWord.KindBrush(kind) ?? VoiceText.BrushOf("Clipper.Secondary");
}

/// <summary>A word of a character's inventory (157 C): bright when a run between pauses holds it, dim and dashed otherwise. D233 (169 A): a
/// click puts a cuttable one in the line. D242: its kind's colour.</summary>
public sealed class InventoryWord(InventoryWordDto dto, Action<string>? insert = null, string? kind = null) : ObservableObject
{
    public InventoryWordDto Dto => dto;
    public string? Kind => kind;

    /// <summary>D242: nouns blue, verbs green, adjectives amber, pronouns violet; the others in the usual colours.</summary>
    public static Brush? KindBrush(string? kind) => kind switch
    {
        WordKinds.Noun => VoiceText.BrushOf("Clipper.Accent"),
        WordKinds.Verb => VoiceText.BrushOf("Clipper.Active"),
        WordKinds.Adjective => VoiceText.BrushOf("Clipper.Warning"),
        WordKinds.Pronoun => VoiceText.BrushOf("Clipper.Violet"),
        _ => null,
    };

    public Brush FrameBrush => KindBrush(kind) ?? VoiceText.BrushOf("Clipper.Border");
    public Brush TextBrush => KindBrush(kind) ?? VoiceText.BrushOf(dto.Cuttable ? "Clipper.Text" : "Clipper.Muted");
    public string Text => dto.Text;
    public bool Cuttable => dto.Cuttable;
    public string Tooltip => Loc.Format("Composer.Inventory.Count", ("word", dto.Text), ("count", dto.Count.ToString("N0", Loc.Instance.Culture)));
    public string Plain { get; } = ClipText.Plain(dto.Text);
    public ICommand InsertCommand { get; } = new RelayCommand(() => insert?.Invoke(dto.Text), () => dto.Cuttable && insert is not null);
    public void Relocalize() => Raise(nameof(Tooltip));
}

/// <summary>D233 (169 A): a run of the inventory's «Frases» tab: its words as said and how long it lasts, ▶ and + (into the line). D319: a line joined
/// inside a scene is one more, and says how it is joined.</summary>
public sealed class InventoryRun : ObservableObject
{
    readonly ComposerViewModel _owner;

    public InventoryRun(ComposerViewModel owner, InventoryRunDto dto)
    {
        _owner = owner;
        Dto = dto;
        Plain = ClipText.Plain(dto.Text);
        PlayCommand = new RelayCommand(() => _ = _owner.PlayRunAsync(this));
        InsertCommand = new RelayCommand(() => _owner.Insert(dto.Text));
    }

    public InventoryRunDto Dto { get; }
    public string Plain { get; }
    public long DurationMs => Dto.Join?.DurationMs ?? Dto.EndMs - Dto.StartMs;
    public bool IsJoined => Dto.Join is not null;
    /// <summary>«unida dentro de «the» · unida con una pausa»: each of its joins in order, and one said once (D320).</summary>
    public string JoinText => Dto.Join is { } join ? string.Join(" · ", join.Places.Select(p => PieceRow.JoinLabel(p.Kind, p.Word)).Distinct()) : "";
    /// <summary>The run as the Host takes it back: one stretch, or the pieces of a joined line.</summary>
    public IReadOnlyList<ComposedPieceRef> Refs => Dto.Join?.Pieces ?? [new ComposedPieceRef(Dto.ItemId, Dto.StartMs, Dto.EndMs, Dto.Key)];
    public string Text => Loc.Format("Voices.Quote", ("text", Dto.Text));
    public string Duration => "· " + VoiceText.Seconds(DurationMs);
    public string Key => "run:" + Dto.Key;
    public ICommand PlayCommand { get; }
    public ICommand InsertCommand { get; }
    public string InsertTooltip => Loc.Text("Composer.Inventory.Insert");
    public bool IsPlaying => _owner.PlayingKey == Key;
    public Geometry PlayIcon => IsPlaying ? Icons.Stop : Icons.Play;
    public string PlayTooltip => Loc.Text(IsPlaying ? "Voices.Stop" : "Voices.Play");

    public void RefreshPlaying()
    {
        Raise(nameof(IsPlaying));
        Raise(nameof(PlayIcon));
        Raise(nameof(PlayTooltip));
    }

    public void Relocalize() => Raise(string.Empty);
}

/// <summary>D233 (169 A): a run offered on a missing word's row, with ▶ and «Usar».</summary>
public sealed class MissingSwap : ObservableObject
{
    readonly ComposerViewModel _owner;

    public MissingSwap(ComposerViewModel owner, ComposerEditor editor, ComposedSwapDto dto)
    {
        _owner = owner;
        Dto = dto;
        PlayCommand = new RelayCommand(() => _ = _owner.PlaySwapAsync(editor, this));
        UseCommand = new RelayCommand(() => editor.UseSwap(dto), () => !editor.PiecesBusy);
    }

    public ComposedSwapDto Dto { get; }
    public string Text => Loc.Format("Voices.Quote", ("text", Dto.Text));
    public string Key => "swap:" + Dto.Missing + ":" + Dto.Key;
    public ICommand PlayCommand { get; }
    public ICommand UseCommand { get; }
    public bool IsPlaying => _owner.PlayingKey == Key;
    public Geometry PlayIcon => IsPlaying ? Icons.Stop : Icons.Play;
    public string PlayTooltip => Loc.Text(IsPlaying ? "Voices.Stop" : "Voices.Play");

    public void RefreshPlaying()
    {
        Raise(nameof(IsPlaying));
        Raise(nameof(PlayIcon));
        Raise(nameof(PlayTooltip));
    }

    public void Relocalize() => Raise(string.Empty);
}

/// <summary>A word the line misses (158 A): «"x": Mando did not say it between pauses»; D233 (169 A): the runs that hold it, or the help
/// when none does.</summary>
public sealed class MissingRow(string word, string voice, IReadOnlyList<MissingSwap> swaps) : ObservableObject
{
    public string Text => Loc.Format("Composer.Editor.MissingWord", ("word", word), ("voice", voice));
    public IReadOnlyList<MissingSwap> Swaps => swaps;
    public bool HasSwaps => swaps.Count > 0;
    public bool NoSwaps => swaps.Count == 0;
    public string SwapsHelp => swaps.Count > 0 ? Loc.Format("Composer.Editor.SwapsHelp", ("words", swaps[0].Dto.Replaces)) : "";

    public void Relocalize()
    {
        foreach (var swap in swaps) swap.Relocalize();
        Raise(string.Empty);
    }
}

/// <summary>One of the local model's proposals (157 C): the line with its pieces underlined, ▶, «Ajustar» and «A la Biblioteca».</summary>
public sealed class ProposalCard : ObservableObject
{
    readonly ComposerViewModel _owner;
    bool _saved;
    bool _busy;
    string? _error;

    public ProposalCard(ComposerViewModel owner, ComposedLineDto line, string key)
    {
        _owner = owner;
        Line = line;
        Key = key;
        Parts = line.Pieces.Select((p, i) => new LinePart(p.Text, i % 2 == 1)).ToList();
        PlayCommand = new RelayCommand(() => _ = _owner.PlayProposalAsync(this));
        AdjustCommand = new RelayCommand(() => _owner.OpenEditor(this));
        SaveCommand = new RelayCommand(() => _ = SaveAsync(), () => !_saved && !_busy);
    }

    /// <summary>D222: the model's review of the line, «8/10 · reason» (the reason is the model's own words, shown as data).</summary>
    public bool HasScore => Line.Score is not null;
    public string ScoreText => Line.Score is { } score ? Loc.Format("Composer.Proposal.Score", ("score", score), ("review", Line.Review ?? "")) : "";

    public ComposedLineDto Line { get; }
    public string Key { get; }
    public IReadOnlyList<LinePart> Parts { get; }
    public string PiecesText => Loc.Plural("Composer.Pieces", Line.Pieces.Count);
    public ICommand PlayCommand { get; }
    public ICommand AdjustCommand { get; }
    public ICommand SaveCommand { get; }
    public bool IsPlaying => _owner.PlayingKey == Key;
    public Geometry PlayIcon => IsPlaying ? Icons.Stop : Icons.Play;
    public string PlayTooltip => Loc.Text(IsPlaying ? "Voices.Stop" : "Composer.Play");
    public IReadOnlyList<ComposedPieceRef> Refs => Line.Pieces.Select(p => new ComposedPieceRef(p.ItemId, p.StartMs, p.EndMs, p.Key)).ToList();

    /// <summary>«Enviada a la Biblioteca, pendiente».</summary>
    public bool Saved
    {
        get => _saved;
        private set { Set(ref _saved, value); Raise(nameof(NotSaved)); CommandManager.InvalidateRequerySuggested(); }
    }

    public bool NotSaved => !_saved;

    public string? Error
    {
        get => _error;
        set { Set(ref _error, value); Raise(nameof(HasError)); }
    }

    public bool HasError => _error is not null;

    async Task SaveAsync()
    {
        if (_busy || _saved) return;
        _busy = true;
        Error = null;
        CommandManager.InvalidateRequerySuggested();
        try
        {
            var failure = await _owner.SaveAsync(Refs, ComposedOrigin.Request, _owner.ProposalsModel);
            if (failure is null) Saved = true;
            else Error = VoiceText.Error(failure);
        }
        finally
        {
            _busy = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public void RefreshPlaying()
    {
        Raise(nameof(IsPlaying));
        Raise(nameof(PlayIcon));
        Raise(nameof(PlayTooltip));
    }

    public void Relocalize() => Raise(string.Empty);
}

/// <summary>«Ajustar la frase» / «Escribir la frase» (158 A) in place of the proposals: a line cut again into runs the character said
/// between pauses, its pieces with their takes, and the words no run says, which keep it from being saved.</summary>
public sealed class ComposerEditor : ObservableObject, IPieceOwner
{
    readonly ComposerViewModel _owner;
    readonly bool _typed;
    readonly string? _model;
    string _line;
    string _montaged;
    IReadOnlyList<string> _missing;
    bool _busy;
    bool _saved;
    string? _error;

    public ComposerEditor(ComposerViewModel owner, ComposerCharacterDto character, ComposedLineDto? line, string? model)
    {
        _owner = owner;
        Character = character;
        _typed = line is null;
        _model = string.IsNullOrWhiteSpace(model) ? null : model;
        _line = line?.Text ?? "";
        _montaged = _line.Trim();
        _missing = line?.Missing ?? [];
        MissingRows = Rows(line);
        if (line is not null) ShowPieces(line.Pieces);
        MontageCommand = new RelayCommand(() => _ = MontageAsync(), () => !_busy && _line.Trim().Length > 0);
        ListenCommand = new RelayCommand(() => _ = _owner.PlayEditorAsync(this), () => Pieces.Count > 0 && _missing.Count == 0);
        SaveCommand = new RelayCommand(() => _ = SaveAsync(), () => CanSave);
        BackCommand = new RelayCommand(_owner.CloseEditor);
    }

    public ComposerCharacterDto Character { get; }
    public ObservableCollection<PieceRow> Pieces { get; } = [];
    public string Title => Loc.Text(_typed ? "Composer.Editor.WriteTitle" : "Composer.Editor.Title");
    public string Intro => _model is { } model
        ? Loc.Format("Composer.Editor.FromModel", ("model", model), ("voice", Character.Name))
        : Loc.Format("Composer.Editor.FromTyped", ("voice", Character.Name));
    public ICommand MontageCommand { get; }
    public ICommand ListenCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand BackCommand { get; }

    public string Line
    {
        get => _line;
        set
        {
            if (!Set(ref _line, value ?? "")) return;
            Saved = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    /// <summary>A typed line is saved with its origin; a line from a proposal or the Library keeps the model that proposed it.</summary>
    public ComposedOrigin Origin => _model is null && _typed ? ComposedOrigin.Typed : ComposedOrigin.Request;
    public string? Model => _model;

    /// <summary>Each missing word's row; D233 (169 A): with the runs that hold it (a word missing twice offers them once).</summary>
    public IReadOnlyList<MissingRow> MissingRows { get; private set; }

    List<MissingRow> Rows(ComposedLineDto? line)
    {
        var missing = (line?.Missing ?? []).ToList();
        return missing.Select((word, i) => new MissingRow(word, Character.Name, missing.IndexOf(word) == i
            ? (line?.Swaps ?? []).Where(s => s.Missing == word).Select(s => new MissingSwap(_owner, this, s)).ToList() : [])).ToList();
    }

    /// <summary>Where the caret was last in the line (the view tells): + of the inventory inserts there, at the end when unknown.</summary>
    public int? Caret { get; set; }

    /// <summary>D233: a run or word of the inventory put in the line at the caret, spaced from its neighbours.</summary>
    public void Insert(string text)
    {
        if (_busy) return;
        var at = Caret is { } caret && caret <= _line.Length ? caret : _line.Length;
        var (before, after) = (_line[..at], _line[at..]);
        var lead = before.Length > 0 && !char.IsWhiteSpace(before[^1]) ? " " : "";
        var tail = after.Length > 0 && !char.IsWhiteSpace(after[0]) ? " " : "";
        Line = before + lead + text + tail + after;
        Caret = before.Length + lead.Length + text.Length;
    }

    /// <summary>D233: «Usar» of a run offered for a missing word: the line with the run in place of the words it says, montaged again.</summary>
    public void UseSwap(ComposedSwapDto swap)
    {
        if (_busy) return;
        Caret = null;
        Line = swap.Line;
        _ = MontageAsync();
    }

    public bool HasMissing => _missing.Count > 0;
    public bool HasPieces => Pieces.Count > 0;
    public bool IsEmpty => Pieces.Count == 0 && _missing.Count == 0;
    public bool HasSummary => !IsEmpty;

    /// <summary>«4 piezas · falta 1 palabra», red while a word is missing.</summary>
    public string Summary
    {
        get
        {
            var text = Loc.Format("Composer.Editor.Summary", ("pieces", Pieces.Count.ToString("N0", Loc.Instance.Culture)));
            return _missing.Count > 0 ? text + " · " + Loc.Plural("Composer.Editor.Missing", _missing.Count) : text;
        }
    }

    public IReadOnlyList<ComposedPieceRef> Refs => Pieces.Select(p => p.Ref).ToList();

    /// <summary>Not while a word is missing, without pieces, or with a line changed since it was montaged.</summary>
    bool CanSave => !_busy && !_saved && Pieces.Count > 0 && _missing.Count == 0 && _montaged == _line.Trim();

    public bool Saved
    {
        get => _saved;
        private set { if (Set(ref _saved, value)) CommandManager.InvalidateRequerySuggested(); }
    }

    public string? Error
    {
        get => _error;
        set { Set(ref _error, value); Raise(nameof(HasError)); }
    }

    public bool HasError => _error is not null;
    public bool PiecesBusy => _busy;

    void ShowPieces(IReadOnlyList<ComposedPieceDto> pieces)
    {
        Pieces.Clear();
        for (var i = 0; i < pieces.Count; i++) Pieces.Add(new PieceRow(this, i, pieces[i], PieceRow.InScene(pieces, i)));
    }

    async Task MontageAsync()
    {
        if (_busy) return;
        _busy = true;
        Error = null;
        CommandManager.InvalidateRequerySuggested();
        try
        {
            var text = _line.Trim();
            var line = await _owner.CoverAsync(Character.VoiceId, text);
            _montaged = text;
            _missing = line.Missing;
            MissingRows = Rows(line);
            ShowPieces(line.Pieces);
            Saved = false;
            Raise(string.Empty);
        }
        catch (HostApiException ex)
        {
            Error = VoiceText.Error(ex);
        }
        finally
        {
            _busy = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    async Task SaveAsync()
    {
        if (!CanSave) return;
        _busy = true;
        Error = null;
        CommandManager.InvalidateRequerySuggested();
        try
        {
            var failure = await _owner.SaveAsync(Refs, Origin, _model);
            if (failure is null) Saved = true;
            else Error = VoiceText.Error(failure);
        }
        finally
        {
            _busy = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public void ChangeTake(PieceRow row, int take)
    {
        row.SetTake(take);
        Saved = false;
        CommandManager.InvalidateRequerySuggested();
    }

    public void PlayPiece(PieceRow row) => _ = _owner.PlayPieceAsync(this, row, row.Ref, PieceKey(row));
    public bool IsPiecePlaying(PieceRow row) => _owner.PlayingKey == PieceKey(row);
    public bool ShowsReplacements => true;

    /// <summary>The editor only changes the piece's local ref; «Escuchar», ▶ and «A la Biblioteca» send it.</summary>
    public void EdgesChanged(PieceRow row)
    {
        Saved = false;
        CommandManager.InvalidateRequerySuggested();
    }
    public Task<byte[]> SourceAudioAsync(Guid itemId, long startMs, long lengthMs) => _owner.CopyAudio(itemId, startMs, lengthMs, CancellationToken.None);
    public void PlayTake(PieceRow row, int take) => _ = _owner.PlayPieceAsync(this, row, row.RefOf(take), TakeKey(row, take));
    public bool IsTakePlaying(PieceRow row, int take) => _owner.PlayingKey == TakeKey(row, take);
    static string TakeKey(PieceRow row, int take) => $"take:{row.Index}:{take}";
    public string PieceKey(PieceRow row) => "piece:" + row.Index;
    public bool IsListening => _owner.PlayingKey == "editor";
    public Geometry ListenIcon => IsListening ? Icons.Stop : Icons.Play;

    public void RefreshPlaying()
    {
        foreach (var piece in Pieces) piece.RefreshPlaying();
        foreach (var swap in MissingRows.SelectMany(r => r.Swaps)) swap.RefreshPlaying();
        Raise(nameof(IsListening));
        Raise(nameof(ListenIcon));
    }

    public void Relocalize()
    {
        foreach (var piece in Pieces) piece.Relocalize();
        foreach (var row in MissingRows) row.Relocalize();
        Raise(string.Empty);
    }
}

/// <summary>The project's «Compositor» tab (N2, 157 C, 158 A, D212): ask the local model for lines a character could say with runs it
/// said between pauses, listen to them, adjust them or write one, and send them to the Library pending and without a category; on the
/// right, the character's inventory.</summary>
/// <summary>D229 (168 A): one row of the Compositor's live console: a round as it starts, the model's idea, or a line with its outcome.</summary>
public sealed record ComposerLiveRow(string Text, string Kind, string? Outcome, Brush Foreground);

/// <summary>D229: the live console's texts, as the web client's composer/text.ts writes them.</summary>
public static class ComposerLiveText
{
    /// <summary>«Escribiendo la ronda 2», «Revisando la ronda 2», or «Pidiendo frases al modelo local…» before the first round.</summary>
    /// D232: «Preparando el material de Bender…» once per character, «Escribiendo las ideas · ronda 2», «Montando las frases · ronda 2».
    public static string Stage(ComposerProgressDto? progress) =>
        progress is { Running: true, Paused: true } ? Loc.Text("Composer.Live.Paused")
        : progress is not { Running: true } || progress.Round == 0 ? Loc.Text("Composer.Proposing")
        : progress.Stage == ComposerStages.Preparing ? Loc.Format("Composer.Live.Preparing", ("voice", progress.VoiceName ?? ""))
        : Loc.Format(progress.Stage switch
        {
            ComposerStages.Ideas => "Composer.Live.Ideas",
            ComposerStages.Lines => "Composer.Live.Lines",
            ComposerStages.Reviewing => "Composer.Live.Reviewing",
            _ => "Composer.Live.Writing",
        }, ("round", Number(progress.Round)));

    /// <summary>«Ronda 2 de 6 · 0:41 · 4 de 50 buenas».</summary>
    public static string Counts(ComposerProgressDto progress, TimeSpan elapsed)
    {
        var seconds = (long)Math.Max(0, elapsed.TotalSeconds);
        var time = seconds >= 3600 ? $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}" : $"{seconds / 60}:{seconds % 60:00}";
        return Loc.Format("Composer.Live.Counts", ("round", Number(progress.Round)), ("rounds", Number(progress.Rounds)), ("time", time),
            ("good", Number(progress.Good)), ("wanted", Number(progress.Wanted)));
    }

    /// <summary>How far the request is, 0 to 1: by the good lines found or the rounds done, whichever is further.</summary>
    public static double Share(ComposerProgressDto progress)
    {
        var rounds = progress.Rounds > 0 ? (progress.Round - 1 + (progress.Stage == ComposerStages.Reviewing ? 0.5 : 0)) / progress.Rounds : 0;
        var good = progress.Wanted > 0 ? (double)progress.Good / progress.Wanted : 0;
        return Math.Clamp(Math.Max(rounds, good), 0, 1);
    }

    /// <summary>Each round and its lines, oldest first: a reviewed line with its score (low ones in the warning colour), one waiting for
    /// its review (secondary), or one left out and why (muted).</summary>
    public static List<ComposerLiveRow> Rows(ComposerProgressDto? progress)
    {
        var rows = new List<ComposerLiveRow>();
        if (progress?.RoundLog is not { } rounds) return rows;
        var text = VoiceText.BrushOf("Clipper.Text");
        var secondary = VoiceText.BrushOf("Clipper.Secondary");
        foreach (var round in rounds)
        {
            rows.Add(new ComposerLiveRow(Loc.Format("Composer.Live.Round", ("round", Number(round.Round)), ("count", Number(round.Asked))), "round", null, secondary));
            foreach (var line in round.Lines)
            {
                if (line.Outcome == ComposeOutcomes.Idea)
                {
                    rows.Add(new ComposerLiveRow(Loc.Format("Composer.Live.Idea", ("text", line.Line)), "idea", line.Outcome, text));
                    continue;
                }
                string outcome;
                Brush brush;
                if (line.Score is { } score)
                {
                    // D232: the part the review says fails, in the interface's language.
                    var part = line.Part is { Length: > 0 } p && p != "none" ? Loc.Text("Composer.Live.Part." + p) : null;
                    outcome = string.IsNullOrEmpty(line.Review) ? Loc.Format("Composer.Live.ScoreOnly", ("score", Number(score)))
                        : part is not null ? Loc.Format("Composer.Live.ScorePart", ("score", Number(score)), ("part", part), ("review", line.Review))
                        : Loc.Format("Composer.Live.Score", ("score", Number(score)), ("review", line.Review));
                    brush = score < progress.ReviewMin ? VoiceText.BrushOf("Clipper.Warning") : text;
                }
                else if (line.Outcome == ComposeOutcomes.Used)
                {
                    outcome = Loc.Text("Composer.Live.InReview");
                    brush = secondary;
                }
                else
                {
                    var reason = Loc.Text("Composer.Outcome." + line.Outcome);
                    outcome = Loc.Format("Composer.Live.Out", ("reason", reason.Length > 0 ? char.ToLower(reason[0], Loc.Instance.Culture) + reason[1..] : reason));
                    brush = VoiceText.BrushOf("Clipper.Muted");
                }
                rows.Add(new ComposerLiveRow("  " + Loc.Format("Composer.Live.Line", ("line", line.Line), ("outcome", outcome)), "line", line.Outcome, brush));
            }
        }
        return rows;
    }

    static string Number(int value) => value.ToString("N0", Loc.Instance.Culture);
}

public sealed class ComposerViewModel : ObservableObject
{
    readonly ShellViewModel _shell;
    readonly ProjectViewModel _project;
    readonly DispatcherTimer _refreshSoon;
    readonly DispatcherTimer _playhead;
    readonly PcmPlayer _player = new();
    ComposerDto? _data;
    ComposerCharacterDto? _character;
    InventoryDto? _inventory;
    string _request = "";
    string _search = "";
    bool _proposing;
    bool _proposed;
    string? _proposalsModel;
    string? _error;
    ComposerEditor? _editor;
    int _proposeStamp;
    bool _refreshAgain;
    /// <summary>D229: the running request as the Host last told it, when it was asked here, and the clock that moves its time.</summary>
    ComposerProgressDto? _live;
    DateTime _liveStarted;
    int _liveTicket;
    readonly DispatcherTimer _liveClock;

    public ComposerViewModel(ShellViewModel shell, ProjectViewModel project) : base(followLanguage: true)
    {
        _shell = shell;
        _project = project;
        AudioSource = request => shell.Client.ComposedAudioAsync(project.Item.Id, request);
        InventorySource = voice => shell.Client.InventoryAsync(project.Item.Id, voice);
        KindsSource = voice => shell.Client.WordKindsAsync(project.Item.Id, voice);
        CopyAudio = (item, start, length, stop) => shell.Client.AudioAsync(project.Item.Id, item, start, length, stop);
        ProposeCommand = new RelayCommand(() => _ = ProposeAsync(again: false), () => CanPropose);
        OtherThreeCommand = new RelayCommand(() => _ = ProposeAsync(again: true), () => CanPropose && _proposed);
        WriteCommand = new RelayCommand(() => OpenEditor((ComposedLineDto?)null, null), () => _character is not null);
        // The project banner's buttons while a request runs, as an extraction's.
        PauseRequestCommand = new RelayCommand(async () => await ChangeRequestAsync(id => shell.Client.PauseComposerAsync(id)), () => _proposing);
        ResumeRequestCommand = new RelayCommand(async () => await ChangeRequestAsync(id => shell.Client.ResumeComposerAsync(id)), () => _proposing);
        CancelRequestCommand = new RelayCommand(async () => await ChangeRequestAsync(id => shell.Client.CancelComposerAsync(id)), () => _proposing);
        ShowModelsCommand = shell.ShowModelsCommand;
        _player.Ended += () => SetPlaying(null);
        _player.Failed += ex =>
        {
            SetPlaying(null);
            ShowError(ex is HostApiException typed ? VoiceText.Error(typed) : Loc.Text("Clips.PlayFailed"));
        };
        // The playing piece's playhead on its edges' waveform, as the Library moves a line's.
        _playhead = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
        _playhead.Tick += (_, _) =>
        {
            if (_player.Playing && _editor?.Pieces.FirstOrDefault(p => p.IsPlaying) is { } piece) piece.Playhead(_player.PositionMs);
        };
        _liveClock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _liveClock.Tick += (_, _) => Raise(nameof(LiveCountsText));
        _refreshSoon = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
        _refreshSoon.Tick += async (_, _) => { _refreshSoon.Stop(); if (!_project.Closed) await RefreshAsync(); };
    }

    /// <summary>Where a montage's samples come from; the off-screen renders give synthetic ones.</summary>
    public Func<ComposerMontageRequest, Task<byte[]>> AudioSource { get; set; }

    /// <summary>Where a character's inventory comes from; the off-screen renders give illustrative ones.</summary>
    public Func<Guid, Task<InventoryDto>> InventorySource { get; set; }
    /// <summary>D242: where the words' kinds come from; the off-screen renders give fixed ones.</summary>
    public Func<Guid, Task<WordKindsDto>> KindsSource { get; set; }

    /// <summary>162 C: a file's audio copy for a piece's edges waveform, as the Library reads it.</summary>
    public Func<Guid, long, long, CancellationToken, Task<byte[]>> CopyAudio { get; set; }

    public Guid ProjectId => _project.Item.Id;
    public ComposerDto? Data => _data;
    public IReadOnlyList<ComposerCharacterDto> Characters => _data?.Characters ?? [];
    public int CharacterCount => Characters.Count;
    public ObservableCollection<ProposalCard> Proposals { get; } = [];
    public ObservableCollection<InventoryWord> Words { get; } = [];
    /// <summary>D242 (171 A with colours): «Palabras» by kind, each section in its colour; the words said only in fluent speech last.</summary>
    public ObservableCollection<WordGroup> WordGroups { get; } = [];
    public ICommand ProposeCommand { get; }
    public ICommand OtherThreeCommand { get; }
    public ICommand WriteCommand { get; }
    public ICommand ShowModelsCommand { get; }

    public bool Loaded => _data is not null;
    public bool HasCharacters => Characters.Count > 0;
    public bool NoCharacters => _data is not null && Characters.Count == 0;
    /// <summary>No language model to ask: «Proponer» waits (157 C's states); writing a line needs no model.</summary>
    public bool NoModel => _data?.Blocked == "noModels";

    public ComposerCharacterDto? Character
    {
        get => _character;
        set
        {
            if (value is null || Equals(value, _character)) return;
            var changed = _character?.VoiceId != value.VoiceId;
            _character = value;
            Raise();
            if (!changed) return;
            Stop();
            Proposals.Clear();
            _shown.Clear();
            _proposed = false;
            Error = null;
            Editor = null;
            RaiseProposals();
            _ = LoadInventoryAsync(value.VoiceId);
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public string Request
    {
        get => _request;
        set { if (Set(ref _request, value ?? "")) CommandManager.InvalidateRequerySuggested(); }
    }

    bool CanPropose => !_proposing && _character is not null && _request.Trim().Length > 0 && !NoModel;

    // ------------------------------------------------------------------ proposals

    public bool IsProposing
    {
        get => _proposing;
        private set
        {
            if (!Set(ref _proposing, value)) return;
            if (!value) _requestPaused = false;
            RaiseProposals();
            RaiseBanner();
            _project.Extraction?.OnComposerChanged();
            CommandManager.InvalidateRequerySuggested();
        }
    }

    // ------------------------------------------------------------------ the project banner while a request runs

    bool _requestPaused;
    int _bannerRound, _bannerRounds;

    public ICommand PauseRequestCommand { get; }
    public ICommand ResumeRequestCommand { get; }
    public ICommand CancelRequestCommand { get; }
    public bool ShowRequestPause => _proposing && !_requestPaused;
    public bool ShowRequestResume => _proposing && _requestPaused;
    public string RequestPillText => _bannerRounds == 0 ? Loc.Text("Composer.Banner.Starting")
        : Loc.Format(_requestPaused ? "Composer.Banner.Paused" : "Composer.Banner.Running", ("round", Math.Max(1, _bannerRound)), ("rounds", _bannerRounds));
    public PillKind RequestPillKind => _requestPaused ? PillKind.Warn : PillKind.Info;

    void RaiseBanner()
    {
        foreach (var name in new[] { nameof(ShowRequestPause), nameof(ShowRequestResume), nameof(RequestPillText), nameof(RequestPillKind) }) Raise(name);
    }

    /// <summary>What the Host says of the running request, whichever character it is for.</summary>
    void ApplyBanner(ComposerProgressDto live)
    {
        if (!live.Running) return;
        _requestPaused = live.Paused;
        _bannerRound = live.Round;
        _bannerRounds = live.Rounds;
        RaiseBanner();
        Raise(nameof(LiveStageText));
    }

    async Task ChangeRequestAsync(Func<Guid, Task<ComposerProgressDto>> change)
    {
        try
        {
            ApplyBanner(await change(ProjectId));
        }
        catch (HostApiException ex)
        {
            _shell.ShowError(ex);
        }
    }

    public string? ProposalsModel => _proposalsModel;
    public bool ShowProposalsHead => _proposed || _proposing;
    public string ProposalsModelText => _proposalsModel is { } model ? model + " ·" : "";
    public bool HasProposalsModel => _proposalsModel is not null && _proposed;
    public bool NoProposals => _proposed && !_proposing && Proposals.Count == 0;
    /// <summary>D222: no proposal reached the review's bar; the best are shown anyway, with their scores.</summary>
    public bool ProposalsLowScore => !_proposing && Proposals.Any(p => p.Line.LowScore);

    void RaiseProposals()
    {
        foreach (var name in new[] { nameof(ShowProposalsHead), nameof(ProposalsModelText), nameof(HasProposalsModel), nameof(NoProposals), nameof(ProposalsModel), nameof(ProposalsLowScore) }) Raise(name);
    }

    /// <summary>A failed action of the tab (S0: the error at the action).</summary>
    public string? Error
    {
        get => _error;
        private set { Set(ref _error, value); Raise(nameof(HasError)); }
    }

    public bool HasError => _error is not null;

    /// <summary>A failure outside a card shows where the user looks: in the editor while it is open, otherwise under the proposals.</summary>
    void ShowError(string message)
    {
        if (_editor is { } editor) editor.Error = message;
        else Error = message;
    }

    /// <summary>Every proposal shown since «Proponer» (or the character changed): «Otras tres» leaves them all out.</summary>
    readonly List<string> _shown = [];

    /// <summary>«Proponer» asks for up to Ajustes' lines per category (D222; it can take minutes, «Proponer» and «Más» wait meanwhile);
    /// «Más» asks again leaving out the lines already shown.</summary>
    async Task ProposeAsync(bool again)
    {
        if (_character is not { } character || !CanPropose) return;
        var stamp = ++_proposeStamp;
        if (!again) _shown.Clear();
        var exclude = again ? _shown.ToList() : null;
        Stop();
        _liveStarted = DateTime.UtcNow;
        ShowLive(null);
        _liveClock.Start();
        IsProposing = true;
        Error = null;
        Proposals.Clear();
        RaiseProposals();
        _ = OnProgressAsync();
        try
        {
            var result = await _shell.Client.ProposeAsync(ProjectId, new ComposerProposeRequest(character.VoiceId, _request.Trim(), exclude));
            if (stamp != _proposeStamp || _character?.VoiceId != character.VoiceId) return;
            // «Cancelar» in the banner: nothing is shown, as before «Proponer».
            if (result.Cancelled) return;
            _proposalsModel = result.Model;
            foreach (var line in result.Proposals) Proposals.Add(new ProposalCard(this, line, line.Key));
            _shown.AddRange(result.Proposals.Select(l => l.Key).Where(k => !_shown.Contains(k)));
            _proposed = true;
        }
        catch (HostApiException ex)
        {
            if (stamp == _proposeStamp) Error = VoiceText.Error(ex);
        }
        finally
        {
            if (stamp == _proposeStamp)
            {
                IsProposing = false;
                _liveTicket++;
                _liveClock.Stop();
                ShowLive(null);
            }
            RaiseProposals();
        }
    }

    // ------------------------------------------------------------------ the live console of a request (D229, 168 A)

    public ObservableCollection<ComposerLiveRow> LiveRows { get; } = [];
    public string LiveStageText => ComposerLiveText.Stage(_live);
    public string LiveCountsText => _live is { } live ? ComposerLiveText.Counts(live, DateTime.UtcNow - _liveStarted) : "";
    public bool HasLiveCounts => _live is not null;
    public double LiveShare => _live is { } live ? ComposerLiveText.Share(live) : 0;

    /// <summary>The Host says the running request moved: its round, stage and lines are read again; the newest answer wins.</summary>
    public async Task OnProgressAsync()
    {
        if (!_proposing) return;
        var ticket = ++_liveTicket;
        try
        {
            var live = await _shell.Client.ComposerProgressAsync(ProjectId);
            if (ticket != _liveTicket || !_proposing) return;
            ApplyBanner(live);
            if (live.Running && live.VoiceId == _character?.VoiceId) ShowLive(live);
        }
        catch (HostApiException)
        {
            // The console is a view of the work: a failed read leaves it as it was; the request's own answer still comes.
        }
    }

    /// <summary>Shows a request's state (the off-screen renders give one); rows that did not change stay, so the console keeps its place.</summary>
    public void ShowLive(ComposerProgressDto? live)
    {
        _live = live;
        var rows = ComposerLiveText.Rows(live);
        for (var i = 0; i < rows.Count; i++)
        {
            if (i < LiveRows.Count) { if (LiveRows[i] != rows[i]) LiveRows[i] = rows[i]; }
            else LiveRows.Add(rows[i]);
        }
        while (LiveRows.Count > rows.Count) LiveRows.RemoveAt(LiveRows.Count - 1);
        foreach (var name in new[] { nameof(LiveStageText), nameof(LiveCountsText), nameof(HasLiveCounts), nameof(LiveShare) }) Raise(name);
    }

    /// <summary>Shows given proposals (the off-screen renders).</summary>
    public void ApplyProposals(ComposerProposalsDto result)
    {
        Proposals.Clear();
        _proposalsModel = result.Model;
        foreach (var line in result.Proposals) Proposals.Add(new ProposalCard(this, line, line.Key));
        _shown.Clear();
        _shown.AddRange(result.Proposals.Select(l => l.Key));
        _proposed = true;
        RaiseProposals();
        CommandManager.InvalidateRequerySuggested();
    }

    // ------------------------------------------------------------------ the editor (158 A)

    public ComposerEditor? Editor
    {
        get => _editor;
        private set
        {
            if (!Set(ref _editor, value)) return;
            Raise(nameof(IsEditing));
            Raise(nameof(ShowProposals));
            _shell.RefreshTip();
        }
    }

    public bool IsEditing => _editor is not null;
    public bool ShowProposals => _editor is null;

    public void OpenEditor(ProposalCard card) => OpenEditor(card.Line, _proposalsModel);

    void OpenEditor(ComposedLineDto? line, string? model)
    {
        if (_character is not { } character) return;
        Stop();
        Editor = new ComposerEditor(this, character, line, model);
    }

    public void CloseEditor()
    {
        Stop();
        Editor = null;
    }

    /// <summary>«Ajustar en el Compositor» from the Library (156 A): the clip's character and pieces in the editor.</summary>
    public async Task OpenClipAsync(ClipDto clip)
    {
        _project.IsComposerTab = true;
        if (_data is null) await RefreshAsync();
        if (Characters.FirstOrDefault(c => c.VoiceId == clip.VoiceId) is not { } character) return;
        Character = character;
        var line = new ComposedLineDto(clip.Text, "", clip.Pieces ?? [], []);
        OpenEditor(line, clip.Origin == ComposedOrigin.Typed ? null : clip.Model);
    }

    public Task<ComposedLineDto> CoverAsync(Guid voiceId, string text) => _shell.Client.CoverLineAsync(ProjectId, new ComposerLineRequest(voiceId, text));

    /// <summary>«A la Biblioteca»: pending and without a category; the Library shows it at once. The failure, or null.</summary>
    public async Task<HostApiException?> SaveAsync(IReadOnlyList<ComposedPieceRef> pieces, ComposedOrigin origin, string? model)
    {
        if (_character is not { } character) return null;
        try
        {
            var change = await _shell.Client.SaveComposedAsync(ProjectId, new ComposerMontageRequest(character.VoiceId, pieces, origin, model));
            _project.Library.Apply(_project.Library.Merged(change));
            return null;
        }
        catch (HostApiException ex)
        {
            return ex;
        }
    }

    // ------------------------------------------------------------------ the inventory (157 C, right)

    public string InventoryTitle => _character is { } c ? Loc.Format("Composer.Inventory.Title", ("voice", c.Name)) : "";
    /// <summary>D233 (169 A): «Solo lo que se puede montar: 882 frases enteras, 2.707 tramos».</summary>
    public string InventorySummary => _inventory is { Joined: > 0 } j
        ? Loc.Format("Composer.Inventory.UsableJoined", ("whole", j.Whole.ToString("N0", Loc.Instance.Culture)), ("runs", j.Runs.ToString("N0", Loc.Instance.Culture)),
            ("joined", j.Joined.ToString("N0", Loc.Instance.Culture)))
        : _inventory is { } i ? Loc.Format("Composer.Inventory.Usable", ("whole", i.Whole.ToString("N0", Loc.Instance.Culture)), ("runs", i.Runs.ToString("N0", Loc.Instance.Culture)))
        : "";

    // ------------------------------------------------------------------ D233 (169 A): «Frases» and «Palabras»

    bool _wordsTab;
    bool _showFluent;
    string _sort = "shortest";
    List<InventoryRun> _runs = [];
    IReadOnlyList<InventoryRun> _phrases = [];

    public bool IsPhrasesTab
    {
        get => !_wordsTab;
        set { if (value) SetWordsTab(false); }
    }

    public bool IsWordsTab
    {
        get => _wordsTab;
        set { if (value) SetWordsTab(true); }
    }

    void SetWordsTab(bool words)
    {
        if (_wordsTab == words) return;
        _wordsTab = words;
        if (words) _ = LoadKindsAsync();
        foreach (var name in new[] { nameof(IsPhrasesTab), nameof(IsWordsTab), nameof(SearchHint), nameof(NoMatch) }) Raise(name);
    }

    public string PhrasesTabText => Loc.Format("Composer.Inventory.PhrasesTab", ("count", ((_inventory?.Runs ?? 0) + (_inventory?.Joined ?? 0)).ToString("N0", Loc.Instance.Culture)));
    public string WordsTabText => Loc.Format("Composer.Inventory.WordsTab", ("count", CuttableCount.ToString("N0", Loc.Instance.Culture)));
    public string SearchHint => Loc.Text(_wordsTab ? "Composer.Inventory.SearchWords" : "Composer.Inventory.SearchPhrases");
    int CuttableCount => _inventory?.Words.Count(w => w.Cuttable) ?? 0;
    public string ShowFluentText => Loc.Plural("Composer.Inventory.ShowFluent", (_inventory?.Words.Count ?? 0) - CuttableCount);

    /// <summary>«Mostrar también las N palabras que solo dijo en habla seguida»: it changes only «Palabras», which shows when it is turned on.</summary>
    public bool ShowFluent
    {
        get => _showFluent;
        set
        {
            if (!Set(ref _showFluent, value)) return;
            if (value) SetWordsTab(true);
            FilterWords();
        }
    }

    public bool SortShortest { get => _sort == "shortest"; set { if (value) SetSort("shortest"); } }
    public bool SortLongest { get => _sort == "longest"; set { if (value) SetSort("longest"); } }
    public bool SortAlphabetical { get => _sort == "az"; set { if (value) SetSort("az"); } }
    /// <summary>D319: offered while the inventory has lines joined inside a scene.</summary>
    public bool SortJoined { get => _sort == "joined"; set { if (value) SetSort("joined"); } }
    public bool HasJoined => _inventory is { Joined: > 0 };

    void SetSort(string sort)
    {
        if (_sort == sort) return;
        _sort = sort;
        foreach (var name in new[] { nameof(SortShortest), nameof(SortLongest), nameof(SortAlphabetical), nameof(SortJoined) }) Raise(name);
        FilterPhrases();
    }

    /// <summary>«Frases»: the runs the montage can cut with every word searched, in the order chosen (a new list each time: thousands of rows
    /// in a large project, drawn as they scroll into view).</summary>
    public IReadOnlyList<InventoryRun> Phrases => _phrases;

    /// <summary>The tab shown has nothing for the search.</summary>
    public bool NoMatch => _inventory is not null && _search.Trim().Length > 0 && (_wordsTab ? Words.Count == 0 : _phrases.Count == 0);

    /// <summary>The search over the tab shown, without case or accents: «Frases» keeps the runs with every word searched, «Palabras» the words
    /// that contain any of them.</summary>
    public string Search
    {
        get => _search;
        set
        {
            if (!Set(ref _search, value ?? "")) return;
            FilterWords();
            FilterPhrases();
        }
    }

    /// <summary>D233: + of a run or a click on a word: its text in the editor's line, opening «Escribir la frase» when no editor shows.</summary>
    public void Insert(string text)
    {
        if (_character is null) return;
        if (_editor is null) OpenEditor((ComposedLineDto?)null, null);
        _editor?.Insert(text);
    }

    async Task LoadInventoryAsync(Guid voiceId)
    {
        try
        {
            var inventory = await InventorySource(voiceId);
            if (_character?.VoiceId != voiceId) return;
            ShowInventory(inventory);
        }
        catch (HostApiException ex)
        {
            if (_character?.VoiceId == voiceId) ShowError(VoiceText.Error(ex));
        }
    }

    public void ShowInventory(InventoryDto inventory)
    {
        _inventory = inventory;
        // D242: the kinds follow the inventory; a word new to it is tagged when «Palabras» shows.
        if (_kinds?.VoiceId != inventory.VoiceId || _kindsVersion != inventory.Version) _kindsStale = true;
        if (_wordsTab) _ = LoadKindsAsync();
        _runs = (inventory.Phrases ?? []).Select(p => new InventoryRun(this, p)).ToList();
        FilterWords();
        FilterPhrases();
        foreach (var name in new[] { nameof(InventoryTitle), nameof(InventorySummary), nameof(PhrasesTabText), nameof(WordsTabText), nameof(ShowFluentText), nameof(HasJoined) }) Raise(name);
    }

    void FilterWords()
    {
        var terms = ClipText.Plain(_search).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Words.Clear();
        foreach (var word in _inventory?.Words ?? [])
        {
            if (!word.Cuttable && !_showFluent) continue;
            var kind = word.Cuttable && _kinds?.VoiceId == _inventory!.VoiceId ? _kinds.Kinds.GetValueOrDefault(word.Text) : null;
            var row = new InventoryWord(word, Insert, kind);
            if (terms.Length == 0 || terms.Any(t => row.Plain.Contains(t, StringComparison.Ordinal))) Words.Add(row);
        }
        BuildWordGroups();
        Raise(nameof(NoMatch));
    }

    // ------------------------------------------------------------------ D242: the words by kind

    WordKindsDto? _kinds;
    string? _kindsVersion;
    bool _kindsStale = true;
    bool _kindsLoading;

    void BuildWordGroups()
    {
        WordGroups.Clear();
        var known = _kinds is not null && _kinds.VoiceId == _inventory?.VoiceId;
        if (!known)
        {
            if (Words.Count > 0) WordGroups.Add(new WordGroup(null, Words.ToList()));
        }
        else
        {
            foreach (var kind in WordKinds.All)
                if (Words.Where(w => w.Cuttable && w.Kind == kind).ToList() is { Count: > 0 } list) WordGroups.Add(new WordGroup(kind, list));
            if (Words.Where(w => !w.Cuttable).ToList() is { Count: > 0 } fluent) WordGroups.Add(new WordGroup(WordGroup.Fluent, fluent));
        }
        Raise(nameof(KindsNote));
        Raise(nameof(HasKindsNote));
    }

    /// <summary>«Ordenando las palabras por tipo…» while the model tags them; «…cuando no se esté extrayendo» when it could not.</summary>
    public string KindsNote => _kindsLoading ? Loc.Text("Composer.Kinds.Tagging")
        : _kinds is { Tagged: false } && _kinds.VoiceId == _inventory?.VoiceId ? Loc.Text("Composer.Kinds.Later") : "";
    public bool HasKindsNote => KindsNote.Length > 0;

    async Task LoadKindsAsync()
    {
        if (_inventory is not { } inventory || _kindsLoading || (!_kindsStale && _kinds?.VoiceId == inventory.VoiceId && _kinds.Tagged)) return;
        _kindsLoading = true;
        _kindsStale = false;
        Raise(nameof(KindsNote));
        Raise(nameof(HasKindsNote));
        try
        {
            var kinds = await KindsSource(inventory.VoiceId);
            if (_inventory?.VoiceId != inventory.VoiceId) return;
            _kinds = kinds;
            _kindsVersion = inventory.Version;
        }
        catch (HostApiException)
        {
            // The words stay in one list; the next time «Palabras» shows they are asked again.
            _kindsStale = true;
        }
        finally
        {
            _kindsLoading = false;
            FilterWords();
        }
    }

    void FilterPhrases()
    {
        var terms = ClipText.Plain(_search).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var rows = _runs.Where(r => terms.All(t => r.Plain.Contains(t, StringComparison.Ordinal)));
        _phrases = (_sort switch
        {
            "longest" => rows.OrderByDescending(r => r.DurationMs).ThenBy(r => r.Dto.Key, StringComparer.Ordinal),
            "joined" => rows.OrderBy(r => r.IsJoined ? 0 : 1),
            "az" => rows.OrderBy(r => r.Plain, StringComparer.Create(Loc.Instance.Culture, true)),
            _ => rows,
        }).ToList();
        Raise(nameof(Phrases));
        Raise(nameof(NoMatch));
    }

    // ------------------------------------------------------------------ playback

    /// <summary>What plays: a proposal's key, «editor» (the whole line) or «piece:n» (one piece of the editor).</summary>
    public string? PlayingKey { get; private set; }

    public Task PlayProposalAsync(ProposalCard card) =>
        PlayAsync(card.Key, new ComposerMontageRequest(_character!.VoiceId, card.Refs, ComposedOrigin.Request, _proposalsModel), ex => card.Error = ex);

    public Task PlayEditorAsync(ComposerEditor editor) =>
        PlayAsync("editor", new ComposerMontageRequest(editor.Character.VoiceId, editor.Refs, editor.Origin, editor.Model), ex => editor.Error = ex);

    public Task PlayPieceAsync(ComposerEditor editor, PieceRow row, ComposedPieceRef piece, string key) =>
        PlayAsync(key, new ComposerMontageRequest(editor.Character.VoiceId, [piece], editor.Origin, editor.Model), ex => editor.Error = ex);

    /// <summary>D233: ▶ of a run of the inventory.</summary>
    public Task PlayRunAsync(InventoryRun run) => _character is not { } character ? Task.CompletedTask
        : PlayAsync(run.Key, new ComposerMontageRequest(character.VoiceId, run.Refs,
            ComposedOrigin.Typed, null), ex => { if (ex is not null) ShowError(ex); });

    /// <summary>D233: ▶ of a run offered for a missing word.</summary>
    public Task PlaySwapAsync(ComposerEditor editor, MissingSwap swap) =>
        PlayAsync(swap.Key, new ComposerMontageRequest(editor.Character.VoiceId, [new ComposedPieceRef(swap.Dto.ItemId, swap.Dto.StartMs, swap.Dto.EndMs, swap.Dto.Key)],
            ComposedOrigin.Typed, null), ex => editor.Error = ex);

    async Task PlayAsync(string key, ComposerMontageRequest request, Action<string?> error)
    {
        if (PlayingKey == key)
        {
            Stop();
            return;
        }
        Stop();
        error(null);
        SetPlaying(key);
        try
        {
            var pcm = await AudioSource(request);
            if (PlayingKey != key) return;
            ComposedAudio.Play(_player, pcm);
        }
        catch (HostApiException ex)
        {
            if (PlayingKey == key) SetPlaying(null);
            error(VoiceText.Error(ex));
        }
    }

    public void Stop()
    {
        _player.Stop();
        SetPlaying(null);
    }

    void SetPlaying(string? key)
    {
        if (PlayingKey == key) return;
        PlayingKey = key;
        foreach (var card in Proposals) card.RefreshPlaying();
        _editor?.RefreshPlaying();
        foreach (var run in _runs) run.RefreshPlaying();
        if (key is null) _playhead.Stop();
        else _playhead.Start();
    }

    /// <summary>The tab or the page goes away: playback stops; the proposals and the editor stay.</summary>
    public void Leave() => Stop();

    // ------------------------------------------------------------------ refresh

    public void RefreshSoon()
    {
        if (!_refreshSoon.IsEnabled) _refreshSoon.Start();
    }

    Task? _refresh;

    /// <summary>Refreshes from the Host; a call while one runs asks for one more and waits for the same task (so «Ajustar en el
    /// Compositor» opens its editor once the characters are there).</summary>
    public Task RefreshAsync()
    {
        if (_refresh is { IsCompleted: false } running)
        {
            _refreshAgain = true;
            return running;
        }
        return _refresh = RunRefreshAsync();
    }

    async Task RunRefreshAsync()
    {
        try
        {
            do
            {
                _refreshAgain = false;
                Apply(await _shell.Client.ComposerAsync(ProjectId));
            } while (_refreshAgain);
        }
        catch (HostApiException ex) when (ex.Code is ErrorCodes.ProjectNotFound or ErrorCodes.LibraryRootUnavailable)
        {
        }
        catch (HostApiException ex)
        {
            _shell.ShowError(ex);
        }
    }

    /// <summary>Shows the Host's characters; the chosen one stays while it exists, and its inventory is read again.</summary>
    public void Apply(ComposerDto data)
    {
        _data = data;
        var keep = Characters.FirstOrDefault(c => c.VoiceId == _character?.VoiceId) ?? Characters.FirstOrDefault();
        if (keep is null)
        {
            _character = null;
            _inventory = null;
            _runs = [];
            _phrases = [];
            Words.Clear();
            Editor = null;
            Proposals.Clear();
            _proposed = false;
        }
        else if (keep.VoiceId == _character?.VoiceId)
        {
            _character = keep;
            // D233: the inventory (thousands of runs in a large project) is read again only when its version changes.
            if (_project.IsComposerTab && (_inventory?.VoiceId != keep.VoiceId || keep.Version.Length == 0 || _inventory.Version != keep.Version))
                _ = LoadInventoryAsync(keep.VoiceId);
        }
        else Character = keep;
        Raise(string.Empty);
        CommandManager.InvalidateRequerySuggested();
        _project.OnComposerChanged();
    }

    protected override void OnLanguageChanged()
    {
        foreach (var card in Proposals) card.Relocalize();
        foreach (var word in Words) word.Relocalize();
        foreach (var run in _runs) run.Relocalize();
        _editor?.Relocalize();
        ShowLive(_live);
        base.OnLanguageChanged();
    }
}
