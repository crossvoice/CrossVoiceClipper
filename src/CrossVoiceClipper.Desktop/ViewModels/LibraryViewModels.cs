using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>A clip's texts as the Library (62 A) shows them, read from its data at every access so a
/// language change only raises them again.</summary>
public static class ClipText
{
    /// <summary>A special sound's group, as a title: «Risa», «Grito», «Llanto o quejido», «Suspiro o esfuerzo».</summary>
    public static string SoundName(string? group) => Loc.Text(group switch
    {
        SoundGroups.Laughter => "Clips.Sound.Laughter",
        SoundGroups.Screams => "Clips.Sound.Screams",
        SoundGroups.CryingWhimpering => "Clips.Sound.Crying",
        SoundGroups.SighsEffort => "Clips.Sound.Sighs",
        _ => "Clips.Sound.Unknown",
    });

    /// <summary>The words in quotes, or a sound's group when it has none.</summary>
    public static string Title(ClipDto clip) => clip.Text.Trim().Length > 0 ? Loc.Format("Voices.Quote", ("text", clip.Text.Trim())) : SoundName(clip.SoundGroup);

    /// <summary>Under the title: the translation, or «Sin palabras» for a sound without words.</summary>
    public static string Under(ClipDto clip) => clip.Kind == ClipKind.Sound && clip.Text.Trim().Length == 0 ? Loc.Text("Clips.NoWords") : clip.Translation?.Trim() ?? "";

    /// <summary>Its category was removed from the project's template: it has an id and no name (review 2).</summary>
    public static bool Retired(ClipDto clip) => clip.CategoryId is not null && clip.CategoryName is null;

    /// <summary>The category's name, «Categoría retirada», or null without a category («Sin categoría»).</summary>
    public static string? Category(ClipDto clip) => clip.CategoryName ?? (clip.CategoryId is not null ? Loc.Text("Clips.RetiredCategory") : null);

    public static string Character(ClipDto clip) => clip.VoiceName is not { } name ? ""
        : clip.VoiceProposed ? Loc.Format("Clips.Proposed", ("name", name)) : name;

    /// <summary>«S01E03 · 12:41».</summary>
    public static string Where(ClipDto clip) => Loc.Format("Clips.Where", ("item", clip.ItemName), ("time", SourceText.Clock(clip.StartMs)));

    /// <summary>«S01E01 · 04:18–04:21».</summary>
    public static string Range(ClipDto clip) =>
        Loc.Format("Clips.Range", ("item", clip.ItemName), ("start", SourceText.Clock(clip.StartMs)), ("end", SourceText.Clock(clip.EndMs)));

    /// <summary>Why a clip is pending, in a few words (the table's state column and the detail's pill).</summary>
    public static string Reason(string reason) => Loc.Text(ReasonKey(reason));

    /// <summary>The catalog key of a reason (D241's reason filter keeps the key, so its choices follow the language).</summary>
    public static string ReasonKey(string reason) => reason switch
    {
        ClipReasons.Voice => "Clips.Reason.Voice",
        ClipReasons.Category => "Clips.Reason.Category",
        ClipReasons.Uncategorized => "Clips.Reason.Uncategorized",
        ClipReasons.Edges => "Clips.Reason.Edges",
        ClipReasons.Transcription => "Clips.Reason.Transcription",
        ClipReasons.Background => "Clips.Reason.Background",
        ClipReasons.TooLong => "Clips.Reason.TooLong",
        ClipReasons.SoundWho => "Clips.Reason.SoundWho",
        ClipReasons.SoundGroup => "Clips.Reason.SoundGroup",
        ClipReasons.Composed => "Clips.Reason.Composed",
        _ => "Clips.Reason.Other",
    };

    public static string MainReason(ClipDto clip) => clip.State != ClipState.Pending ? ""
        // N2 (156 A, 159 B): a composed line is listened to before publishing it, and one from the Compositor needs its category.
        : clip.Composed ? Loc.Text(clip.CategoryId is null ? "Clips.Reason.ComposedNoCategory" : "Clips.Reason.Composed")
        : clip.Reasons.Count > 0 ? Reason(clip.Reasons[0]) : Loc.Text("Clips.Reason.Other");

    /// <summary>N2: where each piece of a composed clip's master ends, from the pieces' lengths scaled to the master (the joins are
    /// crossfaded, so the sum is a little longer).</summary>
    public static IReadOnlyList<long> Joins(ClipDto clip)
    {
        if (clip.Pieces is not { Count: > 1 } pieces) return [];
        var total = Math.Max(1, pieces.Sum(p => p.EndMs - p.StartMs));
        var joins = new List<long>();
        long at = 0;
        for (var i = 0; i + 1 < pieces.Count; i++)
        {
            at += pieces[i].EndMs - pieces[i].StartMs;
            joins.Add(at * clip.DurationMs / total);
        }
        return joins;
    }

    /// <summary>N2: «propuesta por Qwen 3.5 4B», «pedida en el Compositor» or «escrita en el Compositor».</summary>
    public static string Origin(ClipDto clip) => clip.Origin switch
    {
        ComposedOrigin.Request => Loc.Text("Clips.Composed.Requested"),
        ComposedOrigin.Typed => Loc.Text("Clips.Composed.Typed"),
        _ => Loc.Format("Clips.Composed.ByModel", ("model", clip.Model)),
    };

    public static string State(ClipDto clip) => Loc.Text(clip.State switch
    {
        ClipState.Published => "Clips.State.Published",
        ClipState.Rejected => "Clips.State.Rejected",
        _ => "Clips.State.Pending",
    });

    /// <summary>A text without case or accents, for the search (71 A).</summary>
    public static string Plain(string text)
    {
        var decomposed = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var plain = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) plain.Append(c);
        return plain.ToString();
    }
}

/// <summary>One line of «Cómo se decidió»: passed (✓), doubtful (⚠) or a plain fact (ⓘ).</summary>
public sealed record DecisionLine(Geometry Icon, Brush Brush, string Text)
{
    public static DecisionLine Ok(string text) => new(Icons.Check, VoiceText.BrushOf("Clipper.Active"), text);
    public static DecisionLine Doubt(string text) => new(Icons.Alert, VoiceText.BrushOf("Clipper.Warning"), text);
    public static DecisionLine Fact(string text) => new(Icons.Info, VoiceText.BrushOf("Clipper.Secondary"), text);
}

public sealed record ClipFact(string Label, string Value);

/// <summary>A clip in the table (62 A): play, text and translation, character, category, source, duration
/// and state with its first reason; S7 marks the clips the user reviewed.</summary>
public sealed class ClipRow : ObservableObject
{
    readonly LibraryViewModel _owner;

    public ClipRow(LibraryViewModel owner, ClipDto dto)
    {
        _owner = owner;
        Dto = dto;
        PlayCommand = new RelayCommand(() => _owner.Toggle(this));
        PlayOnlyCommand = new RelayCommand(() => _owner.PlayOnly(this));
    }

    public ClipDto Dto { get; private set; }
    /// <summary>N2: a composed line, marked «Compuesta» under its text (156 A).</summary>
    public bool IsComposed => Dto.Composed;
    public string Id => Dto.Id;
    public string Title => ClipText.Title(Dto);
    public string Under => ClipText.Under(Dto);
    public bool HasUnder => Under.Length > 0;
    /// <summary>«Sin palabras» is muted; a translation is secondary text.</summary>
    public bool UnderMuted => Dto.Kind == ClipKind.Sound && Dto.Text.Trim().Length == 0;
    public string Character => ClipText.Character(Dto);
    public bool HasCharacter => Character.Length > 0;
    public string? Category => ClipText.Category(Dto);
    /// <summary>A category still in the template shows as a chip; otherwise a muted text says
    /// «Categoría retirada» or «Sin categoría».</summary>
    public bool HasChip => Dto.CategoryName is not null;
    public string PlainCategory => Dto.Composed && Dto.CategoryId is null ? "—" : Loc.Text(ClipText.Retired(Dto) ? "Clips.RetiredCategory" : "Clips.Filter.NoCategory");
    public string Where => ClipText.Where(Dto);
    public string Duration => VoiceText.Seconds(Dto.DurationMs);
    public bool IsPublished => Dto.State == ClipState.Published;
    public bool IsRejected => Dto.State == ClipState.Rejected;
    public string StateText => ClipText.State(Dto);
    public Brush StateBrush => VoiceText.BrushOf(Dto.State switch
    {
        ClipState.Published => "Clipper.Active",
        ClipState.Rejected => "Clipper.Muted",
        _ => "Clipper.Warning",
    });
    public string Reason => ClipText.MainReason(Dto);
    public bool HasReason => Reason.Length > 0;
    /// <summary>«· revisado» after a published clip the user approved or edited (D112 point 9).</summary>
    public bool ShowReviewed => Dto.Reviewed && Dto.State == ClipState.Published;
    public bool IsPlaying => _owner.PlayingId == Dto.Id;
    public Geometry PlayIcon => IsPlaying ? Icons.Stop : Icons.Play;
    public string PlayTooltip => Loc.Text(IsPlaying ? "Voices.Stop" : "Voices.Play");
    public ICommand PlayCommand { get; }
    /// <summary>Plays the clip without choosing it (the coverage view's list, 156 B).</summary>
    public ICommand PlayOnlyCommand { get; }

    /// <summary>The words the search looks in: the text and the translation (71 A).</summary>
    public string Searchable { get; private set; } = "";

    // 227 A: the row's key for the column that orders the table, worked out once while the clip and the language stay the same.
    string? _keyColumn;
    LibraryOrdering.Key _key;

    public LibraryOrdering.Key OrderKey(string column)
    {
        if (_keyColumn == column) return _key;
        _key = LibraryOrdering.KeyOf(Dto, column, ClipText.SoundName(Dto.SoundGroup));
        _keyColumn = column;
        return _key;
    }

    public void Update(ClipDto dto)
    {
        // M2: a clip a read since a revision did not touch comes back as the same object.
        if (ReferenceEquals(dto, Dto) && Searchable.Length > 0) return;
        // A record compares its reasons by reference; every refresh brings a new list (review 7).
        if (dto with { Reasons = Dto.Reasons } == Dto && dto.Reasons.SequenceEqual(Dto.Reasons) && Searchable.Length > 0) return;
        Dto = dto;
        Searchable = ClipText.Plain($"{dto.Text} {dto.Translation}");
        _keyColumn = null;
        Raise(string.Empty);
    }

    public void Relocalize()
    {
        _keyColumn = null;
        Raise(string.Empty);
    }

    public void RefreshPlaying()
    {
        Raise(nameof(IsPlaying));
        Raise(nameof(PlayIcon));
        Raise(nameof(PlayTooltip));
    }
}

/// <summary>One piece of a clip in the editor (72): its span and its character and category.</summary>
public sealed class FragmentDraft : ObservableObject
{
    readonly ClipDetail _owner;
    string? _voiceId;
    string? _categoryId;

    public FragmentDraft(ClipDetail owner, int number, long start, long end, string? voiceId, string? categoryId)
    {
        _owner = owner;
        Number = number;
        Start = start;
        End = end;
        _voiceId = voiceId;
        _categoryId = categoryId;
    }

    public int Number { get; }
    public long Start { get; }
    public long End { get; }
    public string Title => Loc.Format("Clips.Edit.Fragment", ("n", Number.ToString(CultureInfo.CurrentCulture)));
    public string Length => VoiceText.Seconds(End - Start);
    public IReadOnlyList<ClipOptionDto> Voices => _owner.VoiceChoices;
    public IReadOnlyList<ClipCategoryChoiceDto> Categories => _owner.CategoryChoices;

    public string? VoiceId
    {
        get => _voiceId;
        set { if (Set(ref _voiceId, value)) _owner.DraftChanged(); }
    }

    public string? CategoryId
    {
        get => _categoryId;
        set { if (Set(ref _categoryId, value)) _owner.DraftChanged(); }
    }

    public bool NeedsVoice => VoiceId is null;
    public bool NeedsCategory => CategoryId is null;

    public void Relocalize() => Raise(string.Empty);
}

/// <summary>The chosen clip's editor (71 A, 72, D106, D112): its waveform with context, edges, cut marks and a join,
/// its character and category (one row per fragment), «Cómo se decidió» and the actions. Changes are a draft until
/// «Aprobar» or «Guardar cambios» stores them.</summary>
public sealed class ClipDetail : ObservableObject, IPieceOwner
{
    /// <summary>What «Con contexto» opens on each side, what «‹» and «›» add, and how far they go (D112 point 2).</summary>
    public const long ContextStepMs = 5000;
    public const long ContextMaxMs = 30_000;
    public const long MinFragmentMs = 120;

    readonly LibraryViewModel _owner;
    IReadOnlyList<float>? _peaks;
    long _position;
    string? _error;
    string? _saveError;
    bool _saving;
    long _start;
    long _end;
    List<long> _cuts = [];
    ClipDto? _joined;
    bool _context;
    long _before = ContextStepMs;
    long _after = ContextStepMs;
    long _viewStart;
    long _viewEnd;
    long? _fileEnd;
    string? _initialVoice;
    string? _initialCategory;
    // The end was moved while it sounds: it stops there (FollowEdges).
    bool _stopAtEnd;
    ClipLevelDto? _level;

    public ClipDetail(LibraryViewModel owner, ClipRow row)
    {
        _owner = owner;
        Row = row;
        Dto = row.Dto;
        PlayCommand = new RelayCommand(Play);
        StopCommand = new RelayCommand(() => _owner.Stop());
        SplitCommand = new RelayCommand(Split, () => CanSplit);
        JoinCommand = new RelayCommand(ToggleJoin, () => CanJoin);
        UndoCommand = new RelayCommand(Undo, () => CanUndo);
        MoreBeforeCommand = new RelayCommand(() => Widen(before: true), () => _context && _before < ContextMaxMs && _viewStart > 0);
        MoreAfterCommand = new RelayCommand(() => Widen(before: false), () => _context && _after < ContextMaxMs && (_fileEnd is null || _viewEnd < _fileEnd));
        ClearCutsCommand = new RelayCommand(() => CutMarks = [], () => _cuts.Count > 0);
        MainCommand = new RelayCommand(() => _ = _owner.SaveAsync(this), () => CanMain);
        SkipCommand = new RelayCommand(() => _owner.Skip(this), () => !_saving);
        RejectCommand = new RelayCommand(() => _ = _owner.RejectAsync(this), () => !_saving && !IsRejected);
        DeleteCommand = new RelayCommand(() => _ = _owner.DeleteRejectedAsync([Id]), () => !_saving && IsRejected);
        // S9: «Reintentar» repeats what failed: a rejection or an undo, not a save (a save approved a pending clip).
        RetryCommand = new RelayCommand(() => _ = (_retry ?? (() => _owner.SaveAsync(this)))(), () => !_saving);
        DiscardCommand = new RelayCommand(Reset);
        AdjustCommand = new RelayCommand(() => _ = _owner.AdjustAsync(Dto));
        Reset();
        BuildPieces();
    }

    public ClipRow Row { get; private set; }
    /// <summary>The clip as the editor last took it. Its row changes in place when the Library is read again: compared with that one, a
    /// clip cut again while it is open (D322) would look like one with unsaved edges.</summary>
    ClipDto Dto { get; set; }
    public string Id => Dto.Id;
    public Guid ItemId => Dto.ItemId;
    public string Title => Row.Title;
    public string Under => Row.Under;
    public bool HasUnder => Row.HasUnder;
    public bool UnderMuted => Row.UnderMuted;
    public bool IsPublished => Row.IsPublished;
    public bool IsPending => Dto.State == ClipState.Pending;
    public bool IsRejected => Row.IsRejected;
    public bool IsSound => Dto.Kind == ClipKind.Sound;
    public string StateText => Row.StateText;
    public PillKind StateKind => Dto.State switch { ClipState.Published => PillKind.Ok, ClipState.Rejected => PillKind.Neutral, _ => PillKind.Warn };
    public string Reason => Dto.State switch
    {
        ClipState.Published => Loc.Text(Dto.Reviewed ? "Clips.Edit.ReviewedByYou" : "Clips.Reason.None"),
        ClipState.Rejected => Loc.Text("Clips.Edit.RejectedByYou"),
        _ => Row.Reason,
    };
    /// <summary>A pending clip classified with another model or an older text of its category (D22).</summary>
    public bool IsDue => Dto.Due;
    public bool IsPlaying => _owner.PlayingId == Dto.Id || _owner.PlayingId == EditorKey;
    public string EditorKey => "editor:" + Dto.Id;
    public Geometry PlayIcon => IsPlaying ? Icons.Stop : Icons.Play;
    public string PlayTooltip => Loc.Text(IsPlaying ? "Voices.Stop" : "Voices.Play");
    public ICommand PlayCommand { get; }
    public ICommand StopCommand { get; }
    public ICommand SplitCommand { get; }
    public ICommand JoinCommand { get; }
    public ICommand UndoCommand { get; }
    public ICommand MoreBeforeCommand { get; }
    public ICommand MoreAfterCommand { get; }
    public ICommand ClearCutsCommand { get; }
    public ICommand MainCommand { get; }
    public ICommand SkipCommand { get; }
    public ICommand RejectCommand { get; }
    /// <summary>M9.5 (252 C): «Borrar» of a rejected clip, for good.</summary>
    public ICommand DeleteCommand { get; }
    public ICommand RetryCommand { get; }
    public ICommand DiscardCommand { get; }

    // ------------------------------------------------------------------ a composed line (N2, 156 A, 159 B)

    string? _composedCategory;

    /// <summary>A composed line: no edges, cuts, joins or undo; its pieces with their takes, and «Ajustar en el Compositor».</summary>
    public bool IsComposed => Dto.Composed;
    public bool IsReal => !Dto.Composed;
    public ObservableCollection<PieceRow> Pieces { get; } = [];
    public ICommand AdjustCommand { get; }
    public string PiecesChip => Loc.Plural("Clips.Composed.Pieces", Dto.Pieces?.Count ?? 0);
    public string NeverText => Loc.Format("Clips.Composed.Never", ("voice", Dto.VoiceName ?? ""));
    public IReadOnlyList<long> Joins => IsComposed ? ClipText.Joins(Dto) : [];
    public IReadOnlyList<string> JoinLabels => IsComposed ? (Dto.Pieces ?? []).Select(p => p.Text).ToList() : [];

    /// <summary>159 B: a composed line sent from the Compositor has no category, or its category was retired or turned off; one is
    /// chosen here before approving it.</summary>
    public bool NeedsCategory => IsComposed && IsPending && CategoryChoices.All(c => c.Id != Dto.CategoryId);

    /// <summary>The category a composed line is approved with: its own, or the one chosen in 159 B.</summary>
    string? ComposedApproveCategory => NeedsCategory ? _composedCategory : Dto.CategoryId;

    public string? ComposedCategory
    {
        get => _composedCategory;
        set
        {
            if (!Set(ref _composedCategory, value)) return;
            Raise(nameof(NoComposedCategory));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public bool NoComposedCategory => _composedCategory is null;

    void BuildPieces()
    {
        var pieces = Dto.Pieces ?? [];
        // The pieces' lists are new on every refresh: compare by value, so focus and an open row survive «clips.changed».
        if (Pieces.Count == pieces.Count && Pieces.Select(p => p.Piece).Zip(pieces).All(x => SamePiece(x.First, x.Second))) return;
        Pieces.Clear();
        for (var i = 0; i < pieces.Count; i++) Pieces.Add(new PieceRow(this, i, pieces[i], PieceRow.InScene(pieces, i)));
    }

    /// <summary>The pieces with «Bordes» open, by their index in the line, each with whether it shows «Con contexto».</summary>
    public IReadOnlyDictionary<int, bool> OpenEdges() => Pieces.Where(p => p.ShowEdges).ToDictionary(p => p.Index, p => p.IsContextView);

    public void RestoreEdges(IReadOnlyDictionary<int, bool> open)
    {
        foreach (var piece in Pieces)
            if (open.TryGetValue(piece.Index, out var context)) piece.OpenEdges(context);
    }

    static bool SamePiece(ComposedPieceDto a, ComposedPieceDto b) =>
        a with { Takes = b.Takes } == b && a.Takes.SequenceEqual(b.Takes);

    public void ChangeTake(PieceRow row, int take) => _ = _owner.ChangeTakeAsync(this, row, take);
    public void PlayPiece(PieceRow row) => _owner.PlayPiece(this, row);
    public bool IsPiecePlaying(PieceRow row) => _owner.PlayingId == PieceKey(row);
    public string PieceKey(PieceRow row) => $"piece:{Dto.Id}:{row.Index}";
    /// <summary>Another take re-montages the clip as pending: only offered while it is pending, so a decision is never undone quietly.</summary>
    public bool PiecesBusy => _saving || !IsPending;
    public bool ShowsReplacements => false;

    System.Windows.Threading.DispatcherTimer? _edgesTimer;

    /// <summary>D219: changes close together (a drag, then «Restablecer») are sent as one, 400 ms after the last.</summary>
    public void EdgesChanged(PieceRow row)
    {
        if (_edgesTimer is null)
        {
            _edgesTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            _edgesTimer.Tick += (_, _) => { _edgesTimer.Stop(); _ = _owner.SendPiecesAsync(this, Pieces.Select(p => p.Ref).ToList()); };
        }
        _edgesTimer.Stop();
        _edgesTimer.Start();
    }
    public void PlayTake(PieceRow row, int take) { }
    public bool IsTakePlaying(PieceRow row, int take) => false;
    public Task<byte[]> SourceAudioAsync(Guid itemId, long startMs, long lengthMs) => _owner.CopyAudio(itemId, startMs, lengthMs, CancellationToken.None);

    // ------------------------------------------------------------------ the level (D251, 180 A3)

    /// <summary>The gain the clip plays and exports with, read when it is chosen; null until then or when it could not be read.</summary>
    public ClipLevelDto? Level
    {
        get => _level;
        set
        {
            if (!Set(ref _level, value)) return;
            Raise(nameof(HasLevel));
            Raise(nameof(LevelChip));
        }
    }

    public bool HasLevel => _level is { Levelled: true };

    /// <summary>«Volumen igualado · +21 dB».</summary>
    public string LevelChip => _level is { Levelled: true } level ? Loc.Format("Library.Level.Chip", ("gain", LevelText(level.GainDb))) : "";

    /// <summary>The gain context audio is played with, so the clip sounds the same with and without it.</summary>
    public double PlayGainDb => _level is { Levelled: true } level ? level.GainDb : 0;

    /// <summary>A gain in whole decibels with its sign: «+21 dB», «−8 dB», «0 dB».</summary>
    public static string LevelText(double gainDb)
    {
        var rounded = Math.Round(gainDb, MidpointRounding.AwayFromZero);
        var sign = rounded > 0 ? "+" : rounded < 0 ? "−" : "";
        return sign + Math.Abs(rounded).ToString("0", Loc.Instance.Culture) + " dB";
    }

    /// <summary>«S01E01 · 04:18–04:21 · 2,9 s · Clasificado por Qwen 3.5 4B».</summary>
    public string Meta => IsComposed
        ? string.Join(" · ", [Dto.VoiceName ?? Loc.Text("Clips.NoCharacter"), ClipText.Category(Dto) ?? Loc.Text("Clips.Composed.NoCategory"), VoiceText.Seconds(Dto.DurationMs),
            ClipText.Origin(Dto)])
        : string.Join(" · ", [ClipText.Range(Dto), VoiceText.Seconds(Dto.DurationMs),
        Dto.Kind == ClipKind.Sound ? Loc.Text("Clips.Edit.DetectedBySounds") : Loc.Format("Clips.Edit.ClassifiedBy", ("model", Dto.Model))]);

    // ------------------------------------------------------------------ the choices

    public IReadOnlyList<ClipOptionDto> VoiceChoices => _owner.Data?.CharacterChoices ?? [];

    /// <summary>The active categories that fit the clip's kind (D112 point 6).</summary>
    public IReadOnlyList<ClipCategoryChoiceDto> CategoryChoices => (_owner.Data?.CategoryChoices ?? []).Where(c => Dto.Kind == ClipKind.Speech
        ? c.Kind is CategoryKinds.Speech or CategoryKinds.SpeechOrSound
        : c.Kind is CategoryKinds.Sound or CategoryKinds.SpeechOrSound).ToList();

    public ObservableCollection<FragmentDraft> Fragments { get; } = [];
    public bool HasCuts => _cuts.Count > 0;
    public bool OneFragment => _cuts.Count == 0;
    public FragmentDraft? Single => Fragments.Count == 1 ? Fragments[0] : null;

    // ------------------------------------------------------------------ the waveform

    /// <summary>The waveform of what is shown: the master, or the audio copy around the clip.</summary>
    public IReadOnlyList<float>? Peaks
    {
        get => _peaks;
        set => Set(ref _peaks, value);
    }

    public long ViewStart => _viewStart;
    public long ViewEnd => _viewEnd;
    public long ViewDuration => Math.Max(1, _viewEnd - _viewStart);
    /// <summary>The master's waveform serves while the view is the clip as it was.</summary>
    public bool UsesMaster => _viewStart == Dto.StartMs && _viewEnd == Dto.EndMs;
    public string PeaksKey => UsesMaster ? LibraryViewModel.SoundKey(Dto) : $"{Dto.ItemId:N}:{_viewStart}:{_viewEnd}";

    public long RangeStart
    {
        get => _start - _viewStart;
        set
        {
            var start = Math.Clamp(_viewStart + value, 0, _end - MinFragmentMs);
            if (start == _start) return;
            var before = _start;
            _start = start;
            FollowEdges(before, _end);
            Rebuild();
        }
    }

    public long RangeEnd
    {
        get => _end - _viewStart;
        set
        {
            var end = Math.Max(_start + MinFragmentMs, _viewStart + value);
            if (_joined is not null) end = Math.Max(end, _joined.StartMs + MinFragmentMs);
            if (end == _end) return;
            var before = _end;
            _end = end;
            FollowEdges(_start, before);
            Rebuild();
        }
    }

    public long OriginalStart => Dto.StartMs - _viewStart;
    public long OriginalEnd => Dto.EndMs - _viewStart;
    public long Origin => Dto.StartMs - _viewStart;
    /// <summary>The ruler's 0,0; a composed line has no ruler, its pieces' words go under it instead.</summary>
    public long RulerOrigin => IsComposed ? -1 : Origin;
    public long MaxRange => _owner.Data?.MaxClipMs is > 0 and var max && _cuts.Count == 0 ? max : long.MaxValue;

    /// <summary>The cut marks as the waveform draws them, relative to what is shown.</summary>
    public IReadOnlyList<long> CutMarks
    {
        get => _cuts.Select(c => c - _viewStart).ToList();
        set
        {
            var cuts = value.Select(v => v + _viewStart).Where(c => c - _start >= MinFragmentMs && _end - c >= MinFragmentMs).OrderBy(c => c).ToList();
            if (cuts.SequenceEqual(_cuts)) return;
            _cuts = cuts;
            Rebuild();
        }
    }

    public long Position
    {
        get => _position;
        set { if (Set(ref _position, Math.Clamp(value, 0, ViewDuration))) Raise(nameof(TimeText)); }
    }

    /// <summary>The playhead goes with the clip's edges, given as they were: at the start it stays at the start, and one that an edge leaves
    /// outside goes back to it. One put outside on purpose, to hear the context, stays. While it sounds the sound goes on, up to where the
    /// end is now.</summary>
    void FollowEdges(long start, long end)
    {
        long Follow(long at) => at == start || (at > start && at < _start) || (at < end && at >= _end) ? _start : at;
        var now = _viewStart + _position;
        if (!IsPlaying) Position = Follow(now) - _viewStart;
        else if (_end != end && now < end) _stopAtEnd = true;
    }

    /// <summary>«0,8 / 2,9 s»: where the playhead is in the clip, and how long the clip is now.</summary>
    public string TimeText => Loc.Format("Clips.Edit.Time", ("at", ((Math.Max(0, _viewStart + _position - _start)) / 1000.0).ToString("N1", Loc.Instance.Culture)),
        ("length", ((_end - _start) / 1000.0).ToString("N1", Loc.Instance.Culture)));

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

    // ------------------------------------------------------------------ state of the draft

    /// <summary>Anything changed since the clip was read (D112 point 11 asks before it is lost).</summary>
    public bool Dirty => _start != Dto.StartMs || _end != Dto.EndMs || _cuts.Count > 0 || _joined is not null
        || Fragments.Count != 1 || Fragments[0].VoiceId != _initialVoice || Fragments[0].CategoryId != _initialCategory;

    bool AudioChanged => _start != Dto.StartMs || _end != Dto.EndMs || _cuts.Count > 0 || _joined is not null;

    public bool Saving
    {
        get => _saving;
        set
        {
            if (!Set(ref _saving, value)) return;
            Raise(nameof(SavingText));
            Raise(nameof(HasSavingText));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    /// <summary>Cleaning a trimmed clip again takes a few seconds on the graphics card (D112 point 3).</summary>
    public string SavingText => _saving ? Loc.Text(AudioChanged && Dto.Cleaned ? "Clips.Edit.SavingCleaning" : "Clips.Edit.Saving") : "";
    public bool HasSavingText => _saving;

    /// <summary>A failed save, at the action, with «Reintentar» and «Descartar los cambios» (D112 point 11).</summary>
    public string? SaveError
    {
        get => _saveError;
        set { Set(ref _saveError, value); Raise(nameof(HasSaveError)); }
    }

    public bool HasSaveError => SaveError is not null;

    Func<Task>? _retry;
    string _retryKey = "Clips.Edit.Retry";

    /// <summary>S9: the button that repeats the failed action.</summary>
    public string RetryText => Loc.Text(_retryKey);

    /// <summary>A failed action at the editor: its message and, unless it was a save, the action «Reintentar» repeats.</summary>
    public void SetFailure(string message, Func<Task>? retry, string retryKey)
    {
        _retry = retry;
        _retryKey = retryKey;
        Raise(nameof(RetryText));
        SaveError = message;
    }

    /// <summary>Its audio could not be played or read (S0: the error at the action).</summary>
    public string? Error
    {
        get => _error;
        set { Set(ref _error, value); Raise(nameof(HasError)); }
    }

    public bool HasError => Error is not null;

    /// <summary>Why the main action is not possible yet, or empty.</summary>
    public string Hint
    {
        get
        {
            if (IsRejected || _saving || IsComposed) return "";
            if (Fragments.Any(f => f.VoiceId is null)) return Loc.Text(IsSound ? "Clips.Edit.HintWho" : "Clips.Edit.HintVoice");
            if (Fragments.Any(f => f.CategoryId is null)) return Loc.Text("Clips.Edit.HintCategory");
            if (_owner.Data?.MaxClipMs is > 0 and var max && Fragments.Any(f => f.End - f.Start > max))
                return Loc.Format("Clips.Edit.HintTooLong", ("seconds", (max / 1000.0).ToString("N0", Loc.Instance.Culture)));
            return "";
        }
    }

    public bool HasHint => Hint.Length > 0;
    bool Valid => Hint.Length == 0;

    bool CanMain => !_saving && (IsRejected || (IsComposed ? IsPending && ComposedApproveCategory is not null : Valid && (IsPending || Dirty)));

    public string MainText => IsRejected ? Loc.Text("Clips.Edit.Recover")
        : IsPublished ? Loc.Text("Clips.Edit.SaveChanges")
        : _cuts.Count > 0 ? Loc.Format("Clips.Edit.ApproveFragments", ("count", (_cuts.Count + 1).ToString(CultureInfo.CurrentCulture)))
        : Loc.Text("Clips.Edit.ApproveNext");
    public Geometry MainIcon => IsRejected ? Icons.Undo : Icons.Check;
    public bool ShowSkip => IsPending;
    public bool ShowReject => !IsRejected;
    public bool ShowEditing => !IsRejected && !IsComposed;

    // ------------------------------------------------------------------ split, join and undo

    bool CanSplit
    {
        get
        {
            if (_saving || IsRejected) return false;
            var at = _viewStart + _position;
            return at - _start >= MinFragmentMs && _end - at >= MinFragmentMs && _cuts.All(c => Math.Abs(c - at) >= MinFragmentMs);
        }
    }

    void Split()
    {
        if (!CanSplit) return;
        _cuts = [.. _cuts, _viewStart + _position];
        _cuts.Sort();
        Rebuild();
    }

    (ClipDto? Next, string? Problem) NextToJoin() => _owner.NextToJoin(Dto, _start);

    bool CanJoin => !_saving && !IsRejected && (_joined is not null || NextToJoin().Problem is null);

    public string JoinText => Loc.Text(_joined is null ? "Clips.Edit.Join" : "Clips.Edit.Unjoin");

    /// <summary>Why «Unir con el siguiente» is not possible, said on hover (72, case 4).</summary>
    public string JoinTooltip
    {
        get
        {
            if (_joined is not null) return Loc.Text("Clips.Edit.UnjoinHelp");
            var (next, problem) = NextToJoin();
            return problem switch
            {
                null => Loc.Format("Clips.Edit.JoinHelp", ("text", next is null ? "" : ClipText.Title(next))),
                "gap" when next is not null => Loc.Format("Clips.Edit.JoinGap", ("seconds", ((next.StartMs - Dto.EndMs) / 1000.0).ToString("N1", Loc.Instance.Culture))),
                "voice" => Loc.Text("Clips.Edit.JoinVoice"),
                "kind" => Loc.Text("Clips.Edit.JoinKind"),
                "long" => Loc.Text("Clips.Edit.JoinLong"),
                _ => Loc.Text("Clips.Edit.JoinNone"),
            };
        }
    }

    public bool IsJoined => _joined is not null;
    public string JoinedText => _joined is null ? "" : Loc.Format("Clips.Edit.Joined", ("text", ClipText.Title(_joined)));

    void ToggleJoin()
    {
        var before = _end;
        if (_joined is not null)
        {
            _joined = null;
            _end = Math.Min(_end, Dto.EndMs);
            _cuts = _cuts.Where(c => c - _start >= MinFragmentMs && _end - c >= MinFragmentMs).ToList();
        }
        else if (NextToJoin() is { Next: { } next, Problem: null })
        {
            _joined = next;
            _end = Math.Max(_end, next.EndMs);
        }
        FollowEdges(_start, before);
        View();
        Rebuild();
    }

    /// <summary>«Deshacer»: with a draft it is dropped; otherwise the last saved change is undone (D112 point 10).</summary>
    bool CanUndo => !_saving && (Dirty || Dto.UndoSteps > 0);

    public string UndoText => !Dirty && Dto.UndoSteps > 0
        ? Loc.Format("Clips.Edit.UndoCount", ("count", Dto.UndoSteps.ToString(CultureInfo.CurrentCulture)))
        : Loc.Text("Clips.Edit.Undo");

    void Undo()
    {
        if (Dirty) Reset();
        else if (Dto.UndoSteps > 0) _ = _owner.UndoAsync(Dto.Id);
    }

    // ------------------------------------------------------------------ «Cómo se decidió»

    public IReadOnlyList<ClipFact> Facts =>
    [
        new(Loc.Text("Clips.Detail.Character"), Row.HasCharacter ? Row.Character : Loc.Text("Clips.NoCharacter")),
        new(Loc.Text("Clips.Detail.Category"), ClipText.Category(Dto) ?? Loc.Text("Clips.Filter.NoCategory")),
        new(Loc.Text("Clips.Detail.Source"), ClipText.Range(Dto)),
        new(Loc.Text("Clips.Detail.Duration"), Row.Duration),
        Dto.Kind == ClipKind.Sound
            ? new(Loc.Text("Clips.Detail.DetectedBy"), Loc.Text("Clips.SoundModel"))
            : new(Loc.Text("Clips.Detail.ClassifiedBy"), Dto.Model),
    ];

    /// <summary>D241: the language model's own words under «Cómo se decidió»: why it chose the category and why its check confirmed it
    /// or not, in English as it wrote them; a real speech clip classified before they were kept says so.</summary>
    public string ModelReasonText => Dto.ModelReason is { } r ? Loc.Format("Clips.Detail.ModelReason", ("reason", r)) : "";
    public bool HasModelReason => Dto.ModelReason is not null;
    public string CheckReasonText => Dto.CheckReason is { } r ? Loc.Format("Clips.Detail.CheckReason", ("reason", r)) : "";
    public bool HasCheckReason => Dto.CheckReason is not null;
    public bool NoReasonKept => !Dto.Composed && Dto.Kind == ClipKind.Speech && Dto.ModelReason is null && Dto.CheckReason is null;

    /// <summary>«Cómo se decidió», built from its reasons and its data (D24, D102); a clip the user approved or
    /// edited says so instead (D112 point 9).</summary>
    public IReadOnlyList<DecisionLine> Lines
    {
        get
        {
            if (Dto.Reviewed && Dto.State == ClipState.Published) return [DecisionLine.Ok(Loc.Text("Clips.Edit.ReviewedByYou"))];
            var reasons = Dto.Reasons.ToHashSet();
            var lines = new List<DecisionLine>();
            if (Dto.State == ClipState.Rejected) lines.Add(DecisionLine.Fact(Loc.Text("Clips.Edit.RejectedByYou")));
            if (Dto.Due) lines.Add(DecisionLine.Doubt(Loc.Format("Clips.Edit.OtherModel", ("model", Dto.Model))));
            if (Dto.Kind == ClipKind.Speech)
            {
                if (!reasons.Contains(ClipReasons.Voice) && Dto.VoiceName is { } voice) lines.Add(DecisionLine.Ok(Loc.Format("Clips.How.VoiceOk", ("name", voice))));
                else if (Dto.VoiceName is { } doubtful) lines.Add(DecisionLine.Doubt(Loc.Format("Clips.How.VoiceDoubtful", ("name", doubtful))));
                else lines.Add(DecisionLine.Doubt(Loc.Text("Clips.How.VoiceUnknown")));
                if (reasons.Contains(ClipReasons.Uncategorized) || Dto.CategoryId is null) lines.Add(DecisionLine.Doubt(Loc.Text("Clips.How.Uncategorized")));
                else if (Dto.CategoryName is null) lines.Add(DecisionLine.Doubt(Loc.Text("Clips.How.CategoryRetired")));
                else if (reasons.Contains(ClipReasons.Category)) lines.Add(DecisionLine.Doubt(Loc.Format("Clips.How.CategoryDoubtful", ("category", Dto.CategoryName))));
                else lines.Add(DecisionLine.Ok(Loc.Format("Clips.How.CategoryOk", ("category", Dto.CategoryName))));
            }
            else
            {
                var group = ClipText.SoundName(Dto.SoundGroup).ToLower(Loc.Instance.Culture);
                lines.Add(reasons.Contains(ClipReasons.SoundGroup)
                    ? DecisionLine.Doubt(Loc.Format("Clips.How.SoundGroup", ("group", group)))
                    : DecisionLine.Ok(Loc.Format("Clips.How.Sound", ("group", group))));
                if (Dto.VoiceName is not { } who) lines.Add(DecisionLine.Doubt(Loc.Text("Clips.How.WhoUnknown")));
                else if (Dto.VoiceProposed || reasons.Contains(ClipReasons.SoundWho)) lines.Add(DecisionLine.Doubt(Loc.Format("Clips.How.WhoProposed", ("name", who))));
                else lines.Add(DecisionLine.Ok(Loc.Format("Clips.How.WhoCertain", ("name", who))));
            }
            lines.Add(reasons.Contains(ClipReasons.Edges) ? DecisionLine.Doubt(Loc.Text("Clips.How.EdgesDoubtful")) : DecisionLine.Ok(Loc.Text("Clips.How.EdgesOk")));
            if (Dto.Kind == ClipKind.Speech)
                lines.Add(reasons.Contains(ClipReasons.Transcription)
                    ? DecisionLine.Doubt(Loc.Text("Clips.How.TranscriptionDoubtful"))
                    : DecisionLine.Ok(Loc.Text("Clips.How.TranscriptionOk")));
            var background = reasons.Contains(ClipReasons.Background);
            lines.Add(Dto.Cleaned && background ? DecisionLine.Doubt(Loc.Text("Clips.How.CleanedVoiceChanged"))
                : Dto.Cleaned ? DecisionLine.Ok(Loc.Text("Clips.How.Cleaned"))
                : background ? DecisionLine.Doubt(Loc.Text("Clips.How.Background"))
                : DecisionLine.Fact(Loc.Text("Clips.How.NoBackground")));
            if (reasons.Contains(ClipReasons.TooLong)) lines.Add(DecisionLine.Doubt(Loc.Text("Clips.How.TooLong")));
            return lines;
        }
    }

    // ------------------------------------------------------------------ changes

    /// <summary>The draft as the Host saves it (§13).</summary>
    public ClipSaveRequest Request() => IsComposed
        // N2: a composed line is approved whole, with its character and its category (the one chosen in 159 B when it had none).
        ? new(0, Dto.EndMs, null, [new ClipFragmentRequest(Dto.VoiceId, ComposedApproveCategory)], null)
        : new(_start, _end, _cuts.Count == 0 ? null : _cuts.ToList(),
        Fragments.Select(f => new ClipFragmentRequest(Guid.TryParse(f.VoiceId, out var v) ? v : null, f.CategoryId)).ToList(), _joined?.Id);

    /// <summary>Back to the clip as it is stored: its edges, no marks, no join, its character and category.</summary>
    public void Reset()
    {
        _start = Dto.StartMs;
        _end = Dto.EndMs;
        _cuts = [];
        _joined = null;
        _initialVoice = NormalVoice();
        _initialCategory = NormalCategory();
        Fragments.Clear();
        SaveError = null;
        _retry = null;
        View();
        Rebuild();
        Position = Origin;
    }

    /// <summary>The character the editor starts with: the clip's, when it is one of the choices; a special sound whose
    /// character is only proposed starts without one, so it is chosen before approving (D102, review 3).</summary>
    string? NormalVoice() => Dto.VoiceId is { } v && !(Dto.Kind == ClipKind.Sound && Dto.VoiceProposed) && VoiceChoices.Any(c => c.Id == v.ToString("D"))
        ? v.ToString("D") : null;

    string? NormalCategory() => Dto.CategoryId is { } k && CategoryChoices.Any(c => c.Id == k) ? k : null;

    /// <summary>The fragments follow the edges and marks; existing ones keep their choices.</summary>
    void Rebuild()
    {
        var bounds = new List<long> { _start };
        bounds.AddRange(_cuts);
        bounds.Add(_end);
        var kept = Fragments.Select(f => (f.VoiceId, f.CategoryId)).ToList();
        Fragments.Clear();
        for (var i = 0; i + 1 < bounds.Count; i++)
        {
            var (voice, category) = i < kept.Count ? kept[i] : kept.Count > 0 ? kept[^1] : (_initialVoice, _initialCategory);
            Fragments.Add(new FragmentDraft(this, i + 1, bounds[i], bounds[i + 1], voice, category));
        }
        DraftChanged();
        Raise(nameof(RangeStart));
        Raise(nameof(RangeEnd));
        Raise(nameof(CutMarks));
        Raise(nameof(HasCuts));
        Raise(nameof(OneFragment));
        Raise(nameof(Single));
        Raise(nameof(MaxRange));
        Raise(nameof(IsJoined));
        Raise(nameof(JoinedText));
        Raise(nameof(JoinText));
        Raise(nameof(JoinTooltip));
    }

    /// <summary>Something in the draft changed: the actions and texts follow.</summary>
    public void DraftChanged()
    {
        foreach (var name in new[] { nameof(Dirty), nameof(Hint), nameof(HasHint), nameof(MainText), nameof(UndoText), nameof(TimeText) }) Raise(name);
        _owner.DraftChanged(this);
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>What is shown: the clip (or what the draft covers), or the audio copy around it with «Con contexto».</summary>
    void View()
    {
        long start, end;
        if (_context)
        {
            start = Math.Max(0, Math.Min(Dto.StartMs - _before, _start));
            end = Math.Max(Dto.EndMs + _after, _end);
        }
        else
        {
            start = Math.Min(Dto.StartMs, _start);
            end = Math.Max(Dto.EndMs, _end);
        }
        if (_fileEnd is { } fileEnd) end = Math.Min(end, Math.Max(fileEnd, _end));
        var position = _viewStart + _position;
        if (start == _viewStart && end == _viewEnd) return;
        _viewStart = start;
        _viewEnd = end;
        Peaks = null;
        foreach (var name in new[] { nameof(ViewStart), nameof(ViewEnd), nameof(ViewDuration), nameof(UsesMaster), nameof(PeaksKey), nameof(RangeStart), nameof(RangeEnd),
                     nameof(OriginalStart), nameof(OriginalEnd), nameof(Origin), nameof(RulerOrigin), nameof(CutMarks) })
            Raise(name);
        Position = Math.Clamp(position - _viewStart, 0, ViewDuration);
        _owner.ViewChanged(this);
        CommandManager.InvalidateRequerySuggested();
    }

    void SetContext(bool context)
    {
        if (_context == context) return;
        _context = context;
        Raise(nameof(IsClipView));
        Raise(nameof(IsContextView));
        View();
    }

    void Widen(bool before)
    {
        if (before) _before = Math.Min(ContextMaxMs, _before + ContextStepMs);
        else _after = Math.Min(ContextMaxMs, _after + ContextStepMs);
        View();
    }

    /// <summary>The audio copy ends earlier than what was asked: what is shown stops there.</summary>
    public void FileEnds(long endMs)
    {
        if (_fileEnd == endMs) return;
        _fileEnd = endMs;
        View();
    }

    // ------------------------------------------------------------------ playback

    /// <summary>The draft or the context of a cleaned clip is heard cleaned, as its save will clean it (the save cleans when the clip or the
    /// joined one was cleaned).</summary>
    public bool HearsCleaned => Dto.Cleaned || _joined?.Cleaned == true;

    /// <summary>D318: with the option on, a clip somebody speaks in is saved without the room's echo, cleaned or not.</summary>
    public bool HearsNoEcho => Dto.Kind == ClipKind.Speech && _owner.Data?.RemovesEcho == true;

    /// <summary>«Escuchar» starts where the playhead is drawn: where a click put it, or the trim's start (my rule of 2026-12-22).</summary>
    void Play()
    {
        if (IsPlaying)
        {
            _owner.Stop();
            return;
        }
        Error = null;
        var at = _viewStart + _position;
        if (!_context && !AudioChanged)
        {
            // The clip as it is: its master, as the table plays it, from the playhead.
            _owner.PlayMaster(this, at > Dto.StartMs && at < Dto.EndMs ? at - Dto.StartMs : 0);
            return;
        }
        // The draft or the context: the audio copy, from the playhead to the end of the clip (or of what is shown when
        // the playhead is past it).
        var from = at >= _viewStart && at < _viewEnd ? at : _start;
        var to = from < _end ? _end : _viewEnd;
        _owner.PlaySource(this, from, to);
    }

    /// <summary>The player's position: absolute in the copy for the copy, from the master's start for the master.</summary>
    public void Playhead(long positionMs, bool fromCopy)
    {
        Position = (fromCopy ? positionMs : Dto.StartMs + positionMs) - _viewStart;
        if (_stopAtEnd && _viewStart + _position >= _end) _owner.Stop();
    }

    /// <summary>Playback ended or stopped: the playhead goes back to the trim's start, where the next «Escuchar» starts unless a click puts
    /// it elsewhere (my rule of 2026-12-22).</summary>
    public void Played()
    {
        _stopAtEnd = false;
        Position = _start - _viewStart;
    }

    // ------------------------------------------------------------------ refresh

    /// <summary>The Host's data changed: a clip without a draft follows it; a draft stays (a save then says the clip
    /// changed, D112 point 11).</summary>
    public void Update(ClipRow row)
    {
        var dirty = Dirty;
        var sound = LibraryViewModel.SoundKey(Dto);
        Row = row;
        Dto = row.Dto;
        BuildPieces();
        if (!dirty && (_start != Dto.StartMs || _end != Dto.EndMs || Fragments.Count != 1
            || _initialVoice != NormalVoice() || _initialCategory != NormalCategory())) Reset();
        // Cut again under a draft: what is shown goes with the clip's new edges.
        else if (sound != LibraryViewModel.SoundKey(Dto)) View();
        if (sound != LibraryViewModel.SoundKey(Dto)) _owner.SoundChanged(this);
        Raise(string.Empty);
    }

    public void Relocalize()
    {
        foreach (var fragment in Fragments) fragment.Relocalize();
        foreach (var piece in Pieces) piece.Relocalize();
        Raise(string.Empty);
    }

    public void RefreshPlaying()
    {
        foreach (var piece in Pieces) piece.RefreshPlaying();
        Raise(nameof(IsPlaying));
        Raise(nameof(PlayIcon));
        Raise(nameof(PlayTooltip));
    }
}

/// <summary>A choice of a Library filter: everything, or one character, category or kind.</summary>
public sealed class FilterOption(string? id, string? key, string? name) : ObservableObject
{
    public string? Id => id;
    public string Name => key is null ? name ?? "" : Loc.Text(key);
    public void Relocalize() => Raise(nameof(Name));
    public override string ToString() => Name;
}

/// <summary>A category column of the coverage view (156 B).</summary>
public sealed record CoverageColumn(string Id, string Name);

/// <summary>A cell of the coverage view (156 B): a character's published clips in a category (real, or composed and approved), its
/// doubtful real clips there (D240) and its doubtful composed lines.</summary>
public sealed class CoverageCell(LibraryViewModel owner, string voiceId, string voiceName, CoverageColumn column, int real, int doubtful, int composed)
    : ObservableObject
{
    bool _selected;

    public string VoiceId => voiceId;
    public string VoiceName => voiceName;
    public CoverageColumn Column => column;
    public int Real => real;
    public int Doubtful => doubtful;
    public int Composed => composed;
    public string RealText => real.ToString("N0", Loc.Instance.Culture);
    public string DoubtfulText => "+" + doubtful.ToString("N0", Loc.Instance.Culture);
    public bool HasDoubtful => doubtful > 0;
    public string ComposedText => "+" + composed.ToString("N0", Loc.Instance.Culture);
    public bool HasComposed => composed > 0;
    public bool IsEmpty => real == 0 && doubtful == 0 && composed == 0;
    public bool HasCounts => !IsEmpty;
    /// <summary>D228 (167 A): a light blue behind the cell, stronger the more clips it has against the table's fullest cell.</summary>
    public double Heat { get; set; }
    public double HeatOpacity => IsEmpty ? 0 : 0.08 + 0.37 * Heat;
    /// <summary>What a screen reader says: «Mando · friendly · 2 reales · 3 dudosos · 1 compuestas».</summary>
    public string AccessibleName => Loc.Format("Clips.Coverage.Cell", ("voice", voiceName), ("category", column.Name)) + " · " + CountsText;
    public string CountsText => Loc.Format("Clips.Coverage.Counts", ("real", RealText), ("doubtful", doubtful.ToString("N0", Loc.Instance.Culture)),
        ("composed", composed.ToString("N0", Loc.Instance.Culture)));
    public void Relocalize() => Raise(string.Empty);

    public bool IsSelected
    {
        get => _selected;
        set { if (Set(ref _selected, value) && value) owner.SelectCell(this); }
    }

    /// <summary>The cell that was chosen before a refresh, chosen again without asking for its clips twice.</summary>
    public void Keep() => _selected = true;
}

/// <summary>A character's row of the coverage view; since D228 (167 A) it is a column, and holds the cells by character.</summary>
public sealed record CoverageRow(string VoiceId, string Name, IReadOnlyList<CoverageCell> Cells);

/// <summary>D228 (167 A): a category's row of the coverage view, one cell per character (the same cells as <see cref="CoverageRow"/>).</summary>
public sealed record CoverageCategoryRow(CoverageColumn Category, IReadOnlyList<CoverageCell> Cells);

/// <summary>D254 (182 B): a category of the grid under the clip editor, with the published clips it has for the character filter.</summary>
public sealed class CategoryCount : ObservableObject
{
    int _count;
    bool _hasClips;
    bool _selected;

    public CategoryCount(string id, string name, Action<string> filter)
    {
        Id = id;
        Name = name;
        FilterCommand = new RelayCommand(() => filter(Id), () => _hasClips);
    }

    public string Id { get; }
    public string Name { get; }
    /// <summary>The category filter, exactly as its list; a category no clip has is not in that list either.</summary>
    public ICommand FilterCommand { get; }
    public int Count => _count;
    public bool IsEmpty => _count == 0;
    public bool IsSelected => _selected;
    public string CountText => _count == 0 ? "—" : _count.ToString("N0", Loc.Instance.Culture);
    public string Tip => Loc.Format(_hasClips ? "Library.Grid.Tip" : "Library.Grid.TipEmpty", ("category", Name));
    public string AccessibleName => Loc.Format("Library.Grid.Cell", ("category", Name), ("count", _count.ToString("N0", Loc.Instance.Culture)));

    public void Update(int count, bool hasClips, bool selected)
    {
        if (count == _count && hasClips == _hasClips && selected == _selected) return;
        (_count, _hasClips, _selected) = (count, hasClips, selected);
        Raise(string.Empty);
    }

    public void Relocalize() => Raise(string.Empty);
}

public enum ClipStateFilter { All, Published, Pending, Rejected, Composed }

/// <summary>The project's Library (S5, screen 62 A; S7, screen 71 A): its clips filtered by state, character,
/// category, kind and a search, played from their masters, and the chosen clip in the editor (D106, D108–D113).</summary>
public sealed partial class LibraryViewModel : ObservableObject
{
    const string NoCategory = "\u0000none";
    const string RetiredCategory = "\u0000retired";
    const string Speech = "speech";
    const string Sounds = "sounds";
    /// <summary>How long a gap «Unir con el siguiente» bridges (D112 point 5), as the Engine checks it.</summary>
    const long JoinGapMs = 1500;

    readonly ShellViewModel _shell;
    readonly ProjectViewModel _project;
    readonly DispatcherTimer _refreshSoon;
    readonly DispatcherTimer _playhead;
    readonly DispatcherTimer _noticeTimer;
    readonly PcmPlayer _player = new();
    readonly Dictionary<string, IReadOnlyList<float>> _peaks = [];
    readonly HashSet<string> _loading = [];
    ClipLibraryDto? _data;
    readonly List<ClipRow> _all = [];
    // M2: the rows by clip id, so a refresh, playback and the coverage find a row without a scan of the Library.
    readonly Dictionary<string, ClipRow> _byId = new(StringComparer.Ordinal);
    // D231: the «clips.changed» count the shown Library includes, the latest one heard, and whether a refresh was asked for another reason.
    long _revision, _awaited;
    bool _forced;
    bool _refreshing;
    bool _refreshAgain;
    // M2: the next read is of the whole Library (a forced refresh, a tab that opens), not only of what changed since _revision.
    bool _wantWhole;
    ClipStateFilter _state;
    FilterOption _character;
    FilterOption _category;
    FilterOption _kind;
    FilterOption _reason;
    string _search = "";
    string _plainSearch = "";
    ClipRow? _selected;
    ClipDetail? _detail;
    bool _choosing;
    string? _notice;
    string? _noticeUndo;

    public LibraryViewModel(ShellViewModel shell, ProjectViewModel project) : base(followLanguage: true)
    {
        _shell = shell;
        _project = project;
        AudioSource = (clip, start, length, stop) => shell.Client.ClipAudioAsync(project.Item.Id, clip, start, length, stop);
        CopyAudio = (item, start, length, stop) => shell.Client.AudioAsync(project.Item.Id, item, start, length, stop);
        CleanAudio = (item, start, length, clean, stop) => shell.Client.CleanAudioAsync(project.Item.Id, item, start, length, clean, stop);
        ReadyCleaning = () => shell.Client.ReadyCleaningAsync(project.Item.Id);
        LevelSource = (clip, stop) => shell.Client.ClipLevelAsync(project.Item.Id, clip, stop);
        ComposedSource = request => shell.Client.ComposedAudioAsync(project.Item.Id, request);
        DeleteCheck = ids => shell.Client.CheckDeleteClipsAsync(project.Item.Id, new ClipIdsRequest(ids));
        _character = new FilterOption(null, "Clips.Filter.AllCharacters", null);
        _category = new FilterOption(null, "Clips.Filter.AllCategories", null);
        Characters = [_character];
        Categories = [_category];
        Kinds = [new FilterOption(null, "Clips.Filter.AllKinds", null), new FilterOption(Speech, "Clips.Filter.Speech", null), new FilterOption(Sounds, "Clips.Filter.Sounds", null)];
        _kind = Kinds[0];
        _reason = Reasons[0];
        ShowExtractionCommand = new RelayCommand(() => project.IsExtractionTab = true);
        SearchAllCommand = new RelayCommand(() => SetState(ClipStateFilter.All));
        DeleteRejectedCommand = new RelayCommand(() => _ = DeleteRejectedAsync([.. Rows.Select(r => r.Id)]), () => ShowRejectedBar);
        ClearSearchCommand = new RelayCommand(() => Search = "");
        ReclassifyCommand = new RelayCommand(() => _ = ReclassifyAsync(), () => _data is { Due: > 0, Reclassifying: null });
        ReextractCommand = new RelayCommand(() => _ = ReextractAsync(), () => _data is { Clips.Count: > 0 });
        NoticeUndoCommand = new RelayCommand(() => { if (_noticeUndo is { } id) _ = UndoAsync(id); }, () => _noticeUndo is not null);
        CoverageApproveCommand = new RelayCommand(() => _ = CoverageDecideAsync(approve: true), () => CanDecideCoverage);
        CoverageRejectCommand = new RelayCommand(() => _ = CoverageDecideAsync(approve: false), () => CanDecideCoverage);
        _player.Ended += () => SetPlaying(null);
        _player.Failed += ex =>
        {
            SetPlaying(null);
            if (Detail is { } detail) detail.Error = ErrorText(ex);
            if (ex is HostApiException { Code: ErrorCodes.ClipNotFound }) RefreshSoon();
        };
        _refreshSoon = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        _refreshSoon.Tick += async (_, _) =>
        {
            _refreshSoon.Stop();
            if (_project.Closed) return;
            var forced = _forced;
            _forced = false;
            // M2: «clips.changed» alone reads only what changed since the shown revision; anything else reads the whole Library.
            if (forced) await RefreshAsync();
            else if (_awaited > _revision) await ReadAsync(whole: false);
        };
        _playhead = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
        _playhead.Tick += (_, _) =>
        {
            if (Detail is { IsPlaying: true } detail) detail.Playhead(_player.PositionMs, PlayingId == detail.EditorKey);
            // 162 C: a piece's ▶ or «Escuchar» moves the playhead on its edges' waveform.
            else if (_player.Playing && Detail?.Pieces.FirstOrDefault(p => p.IsPlaying) is { } piece) piece.Playhead(_player.PositionMs);
            // The coverage view's waveform follows the clip of its list that plays.
            if (_player.Playing && _coverageSelected is { } shown && PlayingId == shown.Id) CoveragePosition = _player.PositionMs;
        };
        _noticeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
        _noticeTimer.Tick += (_, _) => { _noticeTimer.Stop(); SetNotice(null, null); };
    }

    public Guid ProjectId => _project.Item.Id;
    public ClipLibraryDto? Data => _data;

    /// <summary>Where a clip's samples come from: the Host's 48 kHz mono 16-bit pieces (at most 30 s each).
    /// The off-screen renders give synthetic ones.</summary>
    public Func<string, long, long, CancellationToken, Task<byte[]>> AudioSource { get; set; }
    /// <summary>D251: the gain a clip plays and exports with.</summary>
    public Func<string, CancellationToken, Task<ClipLevelDto>> LevelSource { get; set; }

    /// <summary>Where the audio copy's samples come from (context, a draft, D112 point 2): S4's exact pieces.</summary>
    public Func<Guid, long, long, CancellationToken, Task<byte[]>> CopyAudio { get; set; }

    /// <summary>A cleaned clip's context and draft: the copy cleaned as its save cleans it, in one piece (§13).</summary>
    public Func<Guid, long, long, bool, CancellationToken, Task<byte[]>> CleanAudio { get; set; }

    /// <summary>A cleaned clip is shown: its cleaning is made ready, so its save does not wait for it to start (§13).</summary>
    public Func<Task> ReadyCleaning { get; set; }

    /// <summary>N2: where a composed line's single piece is montaged (▶ of a piece, 156 A).</summary>
    public Func<ComposerMontageRequest, Task<byte[]>> ComposedSource { get; set; }

    /// <summary>The table's rows; M2: a filter or a refresh that changes many of them replaces them in one Reset.</summary>
    public ResettableCollection<ClipRow> Rows { get; } = [];
    public ObservableCollection<FilterOption> Characters { get; private set; }
    public ObservableCollection<FilterOption> Categories { get; private set; }
    public IReadOnlyList<FilterOption> Kinds { get; }
    /// <summary>D241: why a clip waits, as the state column says it: «Todos los motivos» or one reason a doubtful clip has.</summary>
    public ObservableCollection<FilterOption> Reasons { get; private set; } = [new FilterOption(null, "Clips.Filter.AllReasons", null)];
    public ICommand ShowExtractionCommand { get; }
    public ICommand SearchAllCommand { get; }
    public ICommand DeleteRejectedCommand { get; }
    public ICommand ClearSearchCommand { get; }
    public ICommand ReclassifyCommand { get; }
    public ICommand ReextractCommand { get; }
    public ICommand NoticeUndoCommand { get; }

    public bool Loaded => _data is not null;
    public bool IsEmpty => _data is { Clips.Count: 0 };
    public bool HasClips => _data is { Clips.Count: > 0 };
    public bool NoMatches => HasClips && Rows.Count == 0;
    public int Total => _data?.Total ?? 0;

    // ------------------------------------------------------------------ filters (client side)

    public string AllText => Loc.Format("Clips.Filter.All", ("count", (_data?.Total ?? 0).ToString("N0", Loc.Instance.Culture)));
    public string PublishedText => Loc.Format("Clips.Filter.Published", ("count", (_data?.Published ?? 0).ToString("N0", Loc.Instance.Culture)));
    public string PendingText => Loc.Format("Clips.Filter.Pending", ("count", (_data?.Pending ?? 0).ToString("N0", Loc.Instance.Culture)));
    public string RejectedText => Loc.Format("Clips.Filter.Rejected", ("count", (_data?.Rejected ?? 0).ToString("N0", Loc.Instance.Culture)));
    public string ComposedText => Loc.Format("Clips.Filter.Composed", ("count", (_data?.Composed ?? 0).ToString("N0", Loc.Instance.Culture)));
    /// <summary>N2 (156 A): «Compuestas» shows once the project has composed lines, or while it is chosen.</summary>
    public bool ShowComposedFilter => _data is { Composed: > 0 } || _state == ClipStateFilter.Composed;

    public bool IsAll
    {
        get => _state == ClipStateFilter.All;
        set { if (value) SetState(ClipStateFilter.All); }
    }

    public bool IsPublished
    {
        get => _state == ClipStateFilter.Published;
        set { if (value) SetState(ClipStateFilter.Published); }
    }

    public bool IsPending
    {
        get => _state == ClipStateFilter.Pending;
        set { if (value) SetState(ClipStateFilter.Pending); }
    }

    public bool IsRejected
    {
        get => _state == ClipStateFilter.Rejected;
        set { if (value) SetState(ClipStateFilter.Rejected); }
    }

    public bool IsComposedFilter
    {
        get => _state == ClipStateFilter.Composed;
        set { if (value) SetState(ClipStateFilter.Composed); }
    }

    AssistantPlaceDto? _place;
    /// <summary>The character and the category the assistant was asked for: choices even while no clip has them.</summary>
    string? _askedCharacter, _askedCategory;

    /// <summary>M8: what the assistant was asked to show: the state, character, category and words, or «Cobertura»; the other filters are
    /// taken off. A place without filters leaves the Library as it is, and one asked before the clips were read waits for them.</summary>
    public async Task ShowAsync(AssistantPlaceDto place)
    {
        if (place.Coverage)
        {
            IsCoverage = true;
            return;
        }
        if (place is { State: null, VoiceId: null, CategoryId: null, Search: null }) return;
        if (Detail is { Dirty: true } detail)
        {
            if (!await _shell.Dialogs.ConfirmAsync(_shell, Loc.Text("Clips.Discard.Caption"), Loc.Text("Clips.Discard.Question"), Loc.Text("Clips.Discard.Consequence"),
                    Loc.Text("Clips.Discard.Action"), true, () => Task.CompletedTask, Loc.Text("Clips.Discard.Keep"))) return;
            detail.Reset();
        }
        _place = place;
        if (_data is not null) ShowPlace();
    }

    void ShowPlace()
    {
        if (_place is not { } place || _data is not { } data) return;
        _place = null;
        IsClipsView = true;
        (_askedCharacter, _askedCategory) = (place.VoiceId?.ToString("D"), place.CategoryId);
        RebuildOptions(data);
        Character = Characters.FirstOrDefault(o => o.Id == _askedCharacter) ?? Characters[0];
        Category = Categories.FirstOrDefault(o => o.Id == place.CategoryId) ?? Categories[0];
        Kind = Kinds[0];
        Reason = Reasons[0];
        Search = place.Search ?? "";
        SetState(place.State switch
        {
            ClipState.Pending => ClipStateFilter.Pending,
            ClipState.Published => ClipStateFilter.Published,
            ClipState.Rejected => ClipStateFilter.Rejected,
            _ => ClipStateFilter.All,
        });
    }

    void SetState(ClipStateFilter state)
    {
        if (_state == state) return;
        _state = state;
        Raise(nameof(IsAll));
        Raise(nameof(IsPublished));
        Raise(nameof(IsPending));
        Raise(nameof(IsRejected));
        Raise(nameof(IsComposedFilter));
        Raise(nameof(ShowComposedFilter));
        Filter();
    }

    // A list's ItemsSource change sets its selection to null for a moment: that is not a choice.
    public FilterOption? Character
    {
        get => _character;
        set
        {
            if (value is null || !Set(ref _character, value)) return;
            if (value.Id != _askedCharacter) _askedCharacter = null;
            Filter();
            BuildCategoryGrid();
        }
    }

    public FilterOption? Category
    {
        get => _category;
        set
        {
            if (value is null || !Set(ref _category, value)) return;
            if (value.Id != _askedCategory) _askedCategory = null;
            Filter();
            BuildCategoryGrid();
        }
    }

    public FilterOption? Kind
    {
        get => _kind;
        set { if (value is not null && Set(ref _kind, value)) Filter(); }
    }

    public FilterOption? Reason
    {
        get => _reason;
        set { if (value is not null && Set(ref _reason, value)) Filter(); }
    }

    /// <summary>The search over the text and the translation, ignoring case and accents (71 A).</summary>
    public string Search
    {
        get => _search;
        set
        {
            if (!Set(ref _search, value ?? "")) return;
            _plainSearch = ClipText.Plain(_search.Trim());
            Raise(nameof(HasSearch));
            Filter();
        }
    }

    public bool HasSearch => _search.Length > 0;
    /// <summary>«Buscar en todos»: the search finds nothing in this state but does in another (73, case 8).</summary>
    public bool ShowSearchAll => NoMatches && _plainSearch.Length > 0 && _state != ClipStateFilter.All
        && _all.Any(r => r.Dto.State != ClipState.Rejected && r.Searchable.Contains(_plainSearch, StringComparison.Ordinal));

    bool Matches(ClipRow row)
    {
        var clip = row.Dto;
        return (_state switch
            {
                ClipStateFilter.All => clip.State != ClipState.Rejected,
                ClipStateFilter.Published => clip.State == ClipState.Published,
                ClipStateFilter.Pending => clip.State == ClipState.Pending,
                ClipStateFilter.Composed => clip.Composed && clip.State != ClipState.Rejected,
                _ => clip.State == ClipState.Rejected,
            })
            && (_character.Id is null || clip.VoiceId?.ToString("D") == _character.Id)
            && (_category.Id is null || (_category.Id switch
            {
                NoCategory => clip.CategoryId is null,
                RetiredCategory => ClipText.Retired(clip),
                _ => clip.CategoryId == _category.Id && clip.CategoryName is not null,
            }))
            && (_kind.Id is null || (_kind.Id == Sounds) == (clip.Kind == ClipKind.Sound))
            && (_reason.Id is null || clip.Reasons.Contains(_reason.Id))
            && (_plainSearch.Length == 0 || row.Searchable.Contains(_plainSearch, StringComparison.Ordinal));
    }

    /// <param name="read">The Library was read, not filtered by hand: a clip being decided can be out of the list before its own answer arrives.</param>
    void Filter(bool read = false)
    {
        var shown = new List<ClipRow>(_all.Count);
        var chosenShown = false;
        foreach (var row in _all)
        {
            if (!Matches(row)) continue;
            shown.Add(row);
            if (ReferenceEquals(row, _selected)) chosenShown = true;
        }
        // 227 A: the project's order, over what the filters show.
        shown = Ordered(shown);
        var reset = false;
        NotifyCollectionChangedEventHandler watch = (_, e) => reset |= e.Action == NotifyCollectionChangedAction.Reset;
        Rows.CollectionChanged += watch;
        try { ListSync.Sync(Rows, shown, r => r.Id, r => r.Id, r => r, (_, _) => { }); }
        finally { Rows.CollectionChanged -= watch; }
        // A draft stays in the editor even when a filter, the search or a refresh takes its clip out of the list
        // (D112 point 11, review 2); a save then says what changed.
        // So does a decision that has not been answered yet: its answer chooses the clip below.
        if (!chosenShown && _detail is not { Dirty: true } && !(read && _detail is { Saving: true })) Choose(Rows.FirstOrDefault());
        // M2: after one Reset of the rows the list is told its chosen row again, so it stays chosen.
        else if (reset && chosenShown) Raise(nameof(Selected));
        Raise(nameof(NoMatches));
        Raise(nameof(ShowSearchAll));
        SizeRejected();
    }

    // ------------------------------------------------------------------ deleting rejected clips (M9.5, 252 C, 253 A)

    long? _rejectedBytes;
    string _sized = "";

    /// <summary>«Rechazados» shows some: the bar over them, with what their audio takes and one button for all of them.</summary>
    public bool ShowRejectedBar => _state == ClipStateFilter.Rejected && Rows.Count > 0;
    public string RejectedBarText => _rejectedBytes is { } size ? Loc.Format("Clips.Delete.Bar", ("size", Display.Bytes(size))) : Loc.Text("Clips.Delete.Checking");
    public string DeleteRejectedText => Loc.Plural("Clips.Delete.All", Rows.Count);

    /// <summary>What the clips listed take, read again when they are others.</summary>
    void SizeRejected()
    {
        List<string> ids = _state == ClipStateFilter.Rejected ? [.. Rows.Select(r => r.Id)] : [];
        var key = string.Join(' ', ids.Order(StringComparer.Ordinal));
        if (key != _sized)
        {
            _sized = key;
            _rejectedBytes = null;
            if (ids.Count > 0) _ = SizeAsync(ids, key);
        }
        foreach (var name in new[] { nameof(ShowRejectedBar), nameof(RejectedBarText), nameof(DeleteRejectedText) }) Raise(name);
    }

    /// <summary>Where the size of some clips comes from; the off-screen renders give theirs.</summary>
    public Func<IReadOnlyList<string>, Task<ClipDeleteCheckDto>> DeleteCheck { get; set; }

    async Task SizeAsync(IReadOnlyList<string> ids, string key)
    {
        // Several filters at once ask once.
        await Task.Delay(150);
        if (key != _sized) return;
        try
        {
            var check = await DeleteCheck(ids);
            if (key != _sized) return;
            _rejectedBytes = check.SizeBytes;
            Raise(nameof(RejectedBarText));
        }
        catch (HostApiException) { if (key == _sized) _sized = ""; }
    }

    /// <summary>«Borrar» of the open rejected clip, or of every one listed: it asks first, with where their audio goes, and nothing brings them back.</summary>
    bool _deleting;

    public async Task DeleteRejectedAsync(IReadOnlyList<string> ids)
    {
        if (ids.Count == 0 || _deleting || Detail is { Saving: true }) return;
        ClipDeleteCheckDto check;
        // A second press while it looks at what would go does not ask twice.
        _deleting = true;
        try { check = await DeleteCheck(ids); }
        catch (HostApiException ex)
        {
            _shell.ShowError(ex);
            RefreshSoon();
            return;
        }
        finally { _deleting = false; }
        var consequence = Loc.Format(check.FitsRecycleBin ? "Clips.Delete.Recycled" : "Clips.Delete.Forever", ("size", Display.Bytes(check.SizeBytes))) + " " + Loc.Plural("Clips.Delete.NoUndo", check.Clips);
        if (check.Exported > 0) consequence += "\n\n" + Loc.Plural("Assistant.Do.ClipsDelete.Exported", check.Exported);
        await _shell.Dialogs.ConfirmAsync(_shell, Loc.Text("Clips.Edit.Delete"), Loc.Plural("Clips.Delete.Question", check.Clips), consequence, Loc.Plural("Assistant.Button.DeleteClips.Marked", check.Clips), true, async () =>
        {
            Stop();
            var index = _selected is null ? -1 : Rows.IndexOf(_selected);
            try
            {
                // The editor of another clip with a draft stays as it is.
                var from = Detail is { Dirty: true } draft && !ids.Contains(draft.Id) ? null : Detail;
                ApplyChange(await _shell.Client.DeleteClipsAsync(ProjectId, new ClipIdsRequest(ids)), index, from);
                SetNotice(Loc.Plural("Clips.Notice.Deleted", ids.Count), null);
            }
            catch (HostApiException)
            {
                RefreshSoon();
                throw;
            }
        });
    }

    /// <summary>The character and category choices follow the clips; a choice that still exists stays.</summary>
    void RebuildOptions(ClipLibraryDto data)
    {
        var characters = data.Voices.Select(v => (v.Id, v.Name)).ToList();
        if (_askedCharacter is not null && characters.All(c => c.Id != _askedCharacter) && data.CharacterChoices?.FirstOrDefault(v => v.Id == _askedCharacter) is { } wanted)
            characters.Add((wanted.Id, wanted.Name));
        if (!characters.SequenceEqual(Characters.Skip(1).Select(o => (o.Id!, o.Name))))
        {
            var options = new ObservableCollection<FilterOption> { Characters[0] };
            foreach (var (id, name) in characters) options.Add(new FilterOption(id, null, name));
            var keep = options.FirstOrDefault(o => o.Id == _character.Id) ?? options[0];
            Characters = options;
            Raise(nameof(Characters));
            _character = keep;
            Raise(nameof(Character));
        }
        // M2: one pass over the clips gathers what the category and reason choices need.
        var named = new HashSet<string>(StringComparer.Ordinal);
        var waiting = new HashSet<string>(StringComparer.Ordinal);
        bool retired = false, none = false;
        foreach (var clip in data.Clips)
        {
            if (clip.CategoryId is null) none = true;
            else if (clip.CategoryName is not null) named.Add(clip.CategoryId);
            else retired = true;
            if (clip.State == ClipState.Pending)
                foreach (var reason in clip.Reasons) waiting.Add(reason);
        }
        // Categories still in the template by name; every removed one is one choice, «Categoría retirada»
        // (review 2), and «Sin categoría» is for clips without one.
        var categories = data.Categories.Where(c => c.Name.Length > 0 && (named.Contains(c.Id) || c.Id == _askedCategory)).Select(c => (c.Id, c.Name)).ToList();
        if (retired) categories.Add((RetiredCategory, ""));
        if (none) categories.Add((NoCategory, ""));
        if (!categories.SequenceEqual(Categories.Skip(1).Select(o => (o.Id!, o.Id is NoCategory or RetiredCategory ? "" : o.Name))))
        {
            var options = new ObservableCollection<FilterOption> { Categories[0] };
            foreach (var (id, name) in categories)
                options.Add(id switch
                {
                    NoCategory => new FilterOption(NoCategory, "Clips.Filter.NoCategory", null),
                    RetiredCategory => new FilterOption(RetiredCategory, "Clips.RetiredCategory", null),
                    _ => new FilterOption(id, null, name),
                });
            var keep = options.FirstOrDefault(o => o.Id == _category.Id) ?? options[0];
            Categories = options;
            Raise(nameof(Categories));
            _category = keep;
            Raise(nameof(Category));
        }
        // D241: the reasons doubtful clips have, in the order the state column ranks them.
        var reasons = ClipReasons.All.Where(waiting.Contains).ToList();
        if (!reasons.SequenceEqual(Reasons.Skip(1).Select(o => o.Id!)))
        {
            var options = new ObservableCollection<FilterOption> { Reasons[0] };
            foreach (var reason in reasons) options.Add(new FilterOption(reason, ClipText.ReasonKey(reason), null));
            var keep = options.FirstOrDefault(o => o.Id == _reason.Id) ?? options[0];
            Reasons = options;
            Raise(nameof(Reasons));
            _reason = keep;
            Raise(nameof(Reason));
        }
    }

    // ------------------------------------------------------------------ the grid of published clips by category (182 B, D254)

    /// <summary>The project's active categories in their order, each with what a .cvo would hold of it: published clips with a character,
    /// the filter's or anyone.</summary>
    public ObservableCollection<CategoryCount> CategoryGrid { get; } = [];
    public bool ShowCategoryGrid => IsClipsView && CategoryGrid.Count > 0;
    /// <summary>«Mando · 96», the character filter and every clip counted.</summary>
    public string CategoryGridTotal => Loc.Format("Library.Grid.Total", ("who", _character.Name), ("count", CategoryGrid.Sum(c => c.Count).ToString("N0", Loc.Instance.Culture)));

    void BuildCategoryGrid()
    {
        var categories = _data?.CategoryChoices ?? [];
        var counts = categories.ToDictionary(c => c.Id, _ => 0, StringComparer.Ordinal);
        foreach (var row in _all)
        {
            var clip = row.Dto;
            if (clip.State != ClipState.Published || clip.VoiceId is not { } voice || clip.CategoryId is not { } category) continue;
            if (_character.Id is not null && voice.ToString("D") != _character.Id) continue;
            if (counts.TryGetValue(category, out var count)) counts[category] = count + 1;
        }
        // The cells stay while the categories are the same, so nothing blinks under the pointer.
        if (!categories.Select(c => (c.Id, c.Name)).SequenceEqual(CategoryGrid.Select(c => (c.Id, c.Name))))
        {
            CategoryGrid.Clear();
            foreach (var c in categories) CategoryGrid.Add(new CategoryCount(c.Id, c.Name, FilterByCategory));
        }
        var listed = Categories.Where(o => o.Id is not null).Select(o => o.Id!).ToHashSet(StringComparer.Ordinal);
        foreach (var cell in CategoryGrid) cell.Update(counts[cell.Id], listed.Contains(cell.Id), cell.Id == _category.Id);
        Raise(nameof(ShowCategoryGrid));
        Raise(nameof(CategoryGridTotal));
        CommandManager.InvalidateRequerySuggested();
    }

    void FilterByCategory(string id)
    {
        if (Categories.FirstOrDefault(o => o.Id == id) is { } option) Category = option;
    }

    // ------------------------------------------------------------------ reclassification notice (D22)

    /// <summary>The notice above the table: pending clips classified with another model or an older text of their
    /// category, with «Reclasificar» (73, cases 5 and 6).</summary>
    public bool HasDue => _data is { Due: > 0, Reclassifying: null };
    public bool IsReclassifying => _data?.Reclassifying is not null;

    public string DueText
    {
        get
        {
            if (_data is not { Due: > 0 } data) return "";
            var count = data.Due.ToString("N0", Loc.Instance.Culture);
            if (data.DueModels is { Count: > 0 } models)
                return Loc.Format("Clips.Due.Model", ("count", count), ("models", string.Join(", ", models)), ("active", data.ActiveModel ?? ""));
            return Loc.Format("Clips.Due.Category", ("count", count), ("categories", string.Join(", ", (data.DueCategories ?? []).Select(c => Loc.Format("Voices.Quote", ("text", c))))));
        }
    }

    public string ReclassifyingText => _data?.Reclassifying is { } r
        ? Loc.Format("Clips.Due.Running", ("done", r.Done.ToString("N0", Loc.Instance.Culture)), ("total", r.Total.ToString("N0", Loc.Instance.Culture)))
        : "";

    async Task ReclassifyAsync()
    {
        if (_data is not { Due: > 0 } data) return;
        var count = data.Due.ToString("N0", Loc.Instance.Culture);
        var consequence = data.DueModels is { Count: > 0 } models
            ? Loc.Format("Clips.Reclassify.Model", ("models", string.Join(", ", models)), ("active", data.ActiveModel ?? ""))
            : Loc.Format("Clips.Reclassify.Category", ("active", data.ActiveModel ?? ""));
        await _shell.Dialogs.ConfirmAsync(_shell, Loc.Text("Clips.Reclassify.Caption"), Loc.Format("Clips.Reclassify.Question", ("count", count)), consequence,
            Loc.Text("Clips.Reclassify.Action"), false, async () => Apply(await _shell.Client.ReclassifyAsync(ProjectId)));
    }

    async Task ReextractAsync()
    {
        if (_data is not { } data) return;
        var result = await _shell.Dialogs.ReextractLibraryAsync(_shell, ProjectId, _project.Item.Name, data);
        if (result is not null)
        {
            Apply(result);
            _project.IsExtractionTab = true;
        }
    }

    // ------------------------------------------------------------------ selection and editor

    public ClipRow? Selected
    {
        get => _selected;
        // The list sets null when its chosen row leaves it (a filter, the search, a refresh): that is not a choice, and
        // an editor with a draft stays (review 2).
        set { if (value is not null) Choose(value, ask: true); }
    }

    /// <summary>Chooses a clip. Leaving a draft asks first (D112 point 11); the list's selection goes back meanwhile.</summary>
    void Choose(ClipRow? value, bool ask = false)
    {
        if (ReferenceEquals(value, _selected)) return;
        if (ask && !_choosing && _detail is { Dirty: true } detail && value is not null)
        {
            Application.Current?.Dispatcher.BeginInvoke(() => Raise(nameof(Selected)));
            _ = AskDiscardAsync(detail, value);
            return;
        }
        _selected = value;
        Raise(nameof(Selected));
        if (PlayingId is not null && PlayingId != value?.Id) Stop();
        Detail = value is null ? null : new ClipDetail(this, value);
        if (Detail is { IsComposed: false, IsRejected: false, Row.Dto.Cleaned: true }) _ = ReadyCleaningAsync();
    }

    async Task ReadyCleaningAsync()
    {
        // Ready or not, the save says what fails.
        try { await ReadyCleaning(); }
        catch (HostApiException) { }
    }

    async Task AskDiscardAsync(ClipDetail detail, ClipRow target)
    {
        var discard = await _shell.Dialogs.ConfirmAsync(_shell, Loc.Text("Clips.Discard.Caption"), Loc.Text("Clips.Discard.Question"), Loc.Text("Clips.Discard.Consequence"),
            Loc.Text("Clips.Discard.Action"), true, () => Task.CompletedTask, Loc.Text("Clips.Discard.Keep"));
        if (!discard || !ReferenceEquals(Detail, detail)) return;
        detail.Reset();
        if (Rows.Contains(target)) Choose(target);
    }

    /// <summary>Whether any clip has a draft that would be lost (closing the Clipper asks, D112 point 11).</summary>
    public bool HasDraft => Detail is { Dirty: true };

    public ClipDetail? Detail
    {
        get => _detail;
        private set
        {
            if (!Set(ref _detail, value)) return;
            Raise(nameof(HasDetail));
            _shell.RefreshTip();
            if (value is not null && Visible)
            {
                _ = LoadPeaksAsync(value);
                _ = LoadLevelAsync(value);
                Prefetch();
            }
        }
    }

    public bool HasDetail => Detail is not null;

    /// <summary>Waveforms are read only while the Library shows (review 7).</summary>
    bool Visible => _project.IsLibraryTab;

    /// <summary>The next clip of the same file that «Unir con el siguiente» could join, and why not (D112 point 5).</summary>
    public (ClipDto? Next, string? Problem) NextToJoin(ClipDto clip, long draftStart)
    {
        var next = _all.Select(r => r.Dto).Where(c => c.ItemId == clip.ItemId && c.Id != clip.Id && c.State != ClipState.Rejected && c.StartMs > clip.StartMs)
            .OrderBy(c => c.StartMs).FirstOrDefault();
        if (next is null) return (null, "none");
        if (next.StartMs - clip.EndMs > JoinGapMs) return (next, "gap");
        if (next.Kind != clip.Kind) return (next, "kind");
        if (next.VoiceId != clip.VoiceId) return (next, "voice");
        if (_data?.MaxClipMs is > 0 and var max && next.EndMs - draftStart > max) return (next, "long");
        return (next, null);
    }

    public void DraftChanged(ClipDetail detail)
    {
        Raise(nameof(HasDraft));
        // A discarded draft whose clip is no longer listed gives way to the list's first clip.
        if (!detail.Dirty && !detail.Saving && ReferenceEquals(detail, Detail) && !_choosing && _selected is not null && !Rows.Contains(_selected))
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                if (ReferenceEquals(Detail, detail) && !detail.Dirty && _selected is not null && !Rows.Contains(_selected)) Choose(Rows.FirstOrDefault());
            });
    }

    /// <summary>A clip's sound: a clip cut again keeps its name with other edges (D322), so its waveform is another one.</summary>
    public static string SoundKey(ClipDto clip) => $"{clip.Id}:{clip.StartMs}:{clip.EndMs}";

    /// <summary>The open clip was cut again: its level is read again.</summary>
    public void SoundChanged(ClipDetail detail)
    {
        if (ReferenceEquals(detail, Detail) && Visible) _ = LoadLevelAsync(detail);
    }

    /// <summary>What the editor shows changed: its waveform is read again (from the master or the copy).</summary>
    public void ViewChanged(ClipDetail detail)
    {
        if (ReferenceEquals(detail, Detail) && Visible) _ = LoadPeaksAsync(detail);
    }

    async Task LoadPeaksAsync(ClipDetail detail)
    {
        var key = detail.PeaksKey;
        if (_peaks.TryGetValue(key, out var known))
        {
            detail.Peaks = known;
            return;
        }
        if (!_loading.Add(key)) return;
        try
        {
            IReadOnlyList<float> peaks;
            if (detail.UsesMaster)
            {
                var duration = Math.Clamp(detail.ViewDuration, 1, 30_000);
                peaks = Peaks(await AudioSource(detail.Id, 0, duration, CancellationToken.None), 160);
            }
            else
            {
                // The copy in pieces of at most 30 s; a shorter answer means the file ends there.
                var (start, end) = (detail.ViewStart, detail.ViewEnd);
                var pcm = new List<byte>();
                for (var at = start; at < end; at += 30_000)
                {
                    var length = Math.Min(30_000, end - at);
                    var piece = await CopyAudio(detail.ItemId, at, length, CancellationToken.None);
                    pcm.AddRange(piece);
                    if (piece.Length < length * 96 - 96)
                    {
                        if (ReferenceEquals(Detail, detail)) detail.FileEnds(at + piece.Length / 96);
                        break;
                    }
                }
                peaks = Peaks([.. pcm], (int)Math.Clamp((end - start) / 25, 160, 4000));
            }
            if (_peaks.Count > 500) _peaks.Clear();
            _peaks[key] = peaks;
            if (ReferenceEquals(Detail, detail) && detail.PeaksKey == key) detail.Peaks = peaks;
        }
        // No waveform: the frame stays empty and the typed error says why (S0: the error at the action).
        catch (HostApiException ex)
        {
            if (ReferenceEquals(Detail, detail)) detail.Error = VoiceText.Error(ex);
            if (ex.Code == ErrorCodes.ClipNotFound) RefreshSoon();
        }
        finally
        {
            PeaksRead(key, detail);
        }
    }

    /// <summary>A read of the waveform <paramref name="key"/> ended. An editor that shows it still without it gave way to that read when
    /// it was chosen, so it takes it now, or reads it itself and says why not (2026-12-22: after «Guardar cambios» a clip that comes back
    /// under a new id as the list's second or third clip was read ahead while the first was chosen for a moment, and its frame stayed
    /// empty without a word).</summary>
    void PeaksRead(string key, ClipDetail? reader)
    {
        _loading.Remove(key);
        if (Visible && Detail is { Peaks: null } shown && !ReferenceEquals(shown, reader) && shown.PeaksKey == key) _ = LoadPeaksAsync(shown);
    }

    /// <summary>D251 (180 A3): the chosen clip's level, for its chip and for context audio. A failure only leaves the chip out.</summary>
    async Task LoadLevelAsync(ClipDetail detail)
    {
        try
        {
            var level = await LevelSource(detail.Id, CancellationToken.None);
            if (ReferenceEquals(Detail, detail)) detail.Level = level;
        }
        catch (Exception ex) when (ex is HostApiException or System.Net.Http.HttpRequestException or System.IO.IOException or InvalidOperationException or OperationCanceledException)
        {
            if (ReferenceEquals(Detail, detail)) detail.Level = null;
        }
    }

    /// <summary>The next two clips' waveforms are read ahead, so moving on is immediate (I found the prototype
    /// slow from one clip to the next).</summary>
    void Prefetch()
    {
        if (_selected is null) return;
        var index = Rows.IndexOf(_selected);
        foreach (var row in Rows.Skip(index + 1).Take(2))
        {
            var key = SoundKey(row.Dto);
            if (_peaks.ContainsKey(key) || !_loading.Add(key)) continue;
            var id = row.Id;
            var duration = Math.Clamp(row.Dto.DurationMs, 1, 30_000);
            _ = Task.Run(async () =>
            {
                try
                {
                    var peaks = Peaks(await AudioSource(id, 0, duration, CancellationToken.None), 160);
                    Application.Current?.Dispatcher.BeginInvoke(() => { if (_peaks.Count <= 500) _peaks[key] = peaks; });
                }
                catch (HostApiException) { }
                finally { Application.Current?.Dispatcher.BeginInvoke(() => PeaksRead(key, null)); }
            });
        }
    }

    /// <summary>A playback failure as a typed error when the Host gave one (clip.not_found, clip.audio_failed).</summary>
    static string ErrorText(Exception ex) => ex is HostApiException typed ? VoiceText.Error(typed) : Loc.Text("Clips.PlayFailed");

    /// <summary>The loudest sample of each of <paramref name="count"/> stretches of 16-bit mono PCM, scaled so
    /// the loudest stretch fills the height.</summary>
    public static IReadOnlyList<float> Peaks(byte[] pcm, int count)
    {
        var samples = pcm.Length / 2;
        if (samples == 0) return [];
        var peaks = new float[Math.Min(count, samples)];
        for (var i = 0; i < peaks.Length; i++)
        {
            var from = (int)((long)i * samples / peaks.Length);
            var to = (int)((long)(i + 1) * samples / peaks.Length);
            var top = 0;
            for (var j = from; j < to; j++) top = Math.Max(top, Math.Abs((int)(short)(pcm[j * 2] | (pcm[j * 2 + 1] << 8))));
            peaks[i] = top / 32768f;
        }
        var loudest = peaks.Max();
        if (loudest > 0.01f)
            for (var i = 0; i < peaks.Length; i++) peaks[i] /= loudest;
        return peaks;
    }

    // ------------------------------------------------------------------ playback

    /// <summary>The clip playing now (or the editor's «editor:id» while it plays the copy), or null.</summary>
    public string? PlayingId { get; private set; }

    /// <summary>Play or stop a clip's master (one at a time); playing a clip also chooses it.</summary>
    public void Toggle(ClipRow row)
    {
        if (PlayingId == row.Id)
        {
            Stop();
            return;
        }
        if (Selected != row) Selected = row;
        if (Selected != row) return;
        Stop();
        if (Detail is { } detail && detail.Id == row.Id) detail.Error = null;
        var id = row.Id;
        SetPlaying(id);
        _player.Play((start, length, stop) => AudioSource(id, start, length, stop), 0, row.Dto.DurationMs);
    }

    /// <summary>«Escuchar» on the clip as it is: its master, as the table plays it, from where the playhead is.</summary>
    public void PlayMaster(ClipDetail detail, long fromMs)
    {
        Stop();
        var row = detail.Row;
        var id = row.Id;
        SetPlaying(id);
        _player.Play((start, length, stop) => AudioSource(id, start, length, stop), fromMs, row.Dto.DurationMs);
    }

    /// <summary>The editor plays the audio copy: the draft, or from the playhead with context (D112 point 2); a cleaned clip's cleaned as its
    /// save cleans it (and without the room's echo when it loses it), asked once for the whole stretch, so no seam between two cleanings is heard.</summary>
    public void PlaySource(ClipDetail detail, long from, long to)
    {
        Stop();
        var item = detail.ItemId;
        // D251: with the clip's own gain, so it sounds as loud with its context as alone.
        var gain = detail.PlayGainDb;
        SetPlaying(detail.EditorKey);
        var clean = detail.HearsCleaned;
        if (clean || detail.HearsNoEcho)
        {
            Task<byte[]>? whole = null;
            _player.Play(async (start, length, stop) => Levelled(ComposedAudio.Slice(await (whole ??= CleanAudio(item, from, to - from, clean, stop)), start - from, length), gain), from, to);
            return;
        }
        _player.Play(async (start, length, stop) => Levelled(await CopyAudio(item, start, length, stop), gain), from, to);
    }

    /// <summary>D251: context audio (16-bit mono) with the clip's gain, never past −1 dBFS: a passage louder than the clip lowers the gain
    /// of its piece, so it is not clipped (the clip's own audio comes levelled from the Engine).</summary>
    public static byte[] Levelled(byte[] pcm, double gainDb)
    {
        var peak = 0;
        for (var i = 0; i + 1 < pcm.Length; i += 2) peak = Math.Max(peak, Math.Abs((int)(short)(pcm[i] | pcm[i + 1] << 8)));
        var gain = peak > 0 ? Math.Min(gainDb, -1 - 20 * Math.Log10(peak / 32768.0)) : gainDb;
        if (gainDb == 0 || gain == 0) return pcm;
        var factor = Math.Pow(10, gain / 20);
        var result = new byte[pcm.Length];
        for (var i = 0; i + 1 < pcm.Length; i += 2)
        {
            var value = (short)Math.Clamp(Math.Round((short)(pcm[i] | pcm[i + 1] << 8) * factor), short.MinValue, short.MaxValue);
            result[i] = (byte)value;
            result[i + 1] = (byte)(value >> 8);
        }
        return result;
    }

    /// <summary>Plays a clip's master from the coverage view's list (156 B) without changing the table's chosen clip; it chooses the row in
    /// that list, so its waveform below shows what plays (the coverage list has no draft to lose).</summary>
    public void PlayOnly(ClipRow row)
    {
        if (PlayingId == row.Id)
        {
            Stop();
            return;
        }
        Stop();
        if (CellClips.Contains(row)) CoverageSelected = row;
        var id = row.Id;
        SetPlaying(id);
        _player.Play((start, length, stop) => AudioSource(id, start, length, stop), 0, row.Dto.DurationMs);
    }

    /// <summary>N2 (156 A): ▶ of one piece of a composed line, montaged alone.</summary>
    public void PlayPiece(ClipDetail detail, PieceRow row) => _ = PlayPieceAsync(detail, row);

    async Task PlayPieceAsync(ClipDetail detail, PieceRow row)
    {
        var key = detail.PieceKey(row);
        if (PlayingId == key)
        {
            Stop();
            return;
        }
        Stop();
        detail.Error = null;
        SetPlaying(key);
        try
        {
            var clip = detail.Row.Dto;
            var pcm = await ComposedSource(new ComposerMontageRequest(clip.VoiceId ?? Guid.Empty, [row.Ref], clip.Origin ?? ComposedOrigin.Pass, clip.Model));
            if (PlayingId == key) ComposedAudio.Play(_player, pcm);
        }
        catch (HostApiException ex)
        {
            if (PlayingId == key) SetPlaying(null);
            detail.Error = VoiceText.Error(ex);
        }
    }

    public void Stop()
    {
        _player.Stop();
        SetPlaying(null);
    }

    void SetPlaying(string? id)
    {
        if (PlayingId == id) return;
        var was = PlayingId;
        PlayingId = id;
        // Only the rows that stop or start playing change (M2: not a pass over every clip).
        if (was is not null && _byId.TryGetValue(was, out var stopped)) stopped.RefreshPlaying();
        if (id is not null && _byId.TryGetValue(id, out var started)) started.RefreshPlaying();
        Detail?.RefreshPlaying();
        Raise(nameof(CoverageIsPlaying));
        Raise(nameof(CoveragePlayIcon));
        if (id is null && was is not null) Detail?.Played();
        if (id != _coverageSelected?.Id) CoveragePosition = -1;
        if (id is null) _playhead.Stop();
        else _playhead.Start();
    }

    // ------------------------------------------------------------------ the coverage view (N2, 156 B)

    bool _coverage;
    (string Voice, string Category)? _cellKey;
    CoverageCell? _cell;
    ClipRow? _coverageSelected;
    bool _deciding;
    string? _coverageError;
    IReadOnlyList<float>? _coveragePeaks;

    /// <summary>«Clips | Cobertura» at the top of the list panel.</summary>
    public bool IsCoverage
    {
        get => _coverage;
        set
        {
            if (_coverage == value) return;
            _coverage = value;
            Raise();
            Raise(nameof(IsClipsView));
            Raise(nameof(ShowCategoryGrid));
            Stop();
            BuildCoverage();
            _shell.RefreshTip();
        }
    }

    public bool IsClipsView
    {
        get => !_coverage;
        set { if (value) IsCoverage = false; }
    }

    public ObservableCollection<CoverageColumn> CoverageColumns { get; } = [];
    public ObservableCollection<CoverageRow> CoverageRows { get; } = [];
    /// <summary>D228 (167 A): the table as shown, a row per category and a column per character, so it grows down and never sideways.</summary>
    public ObservableCollection<CoverageCategoryRow> CoverageCategoryRows { get; } = [];
    /// <summary>The characters' share of the width against the category column (2*): 1.5* per character, at least 3*.</summary>
    public GridLength CoverageCellsWidth => new(Math.Max(2, CoverageRows.Count) * 1.5, GridUnitType.Star);
    public ResettableCollection<ClipRow> CellClips { get; } = [];
    public ICommand CoverageApproveCommand { get; }
    public ICommand CoverageRejectCommand { get; }
    public bool NoCoverage => CoverageRows.Count == 0;
    /// <summary>«Clips reales · », «+dudosos · » in amber and «+compuestas dudosas» in violet, as the cells' numbers (D240).</summary>
    public string LegendReal => Legend()[0];
    public string LegendDoubtful => Legend().ElementAtOrDefault(1) ?? "";
    public string LegendComposed => Legend().ElementAtOrDefault(2) ?? "";

    static string[] Legend() => System.Text.RegularExpressions.Regex.Split(Loc.Text("Clips.Coverage.Legend"), @"(?=\+)");

    public bool HasCell => _cell is not null;
    public string CellTitle => _cell is { } c ? Loc.Format("Clips.Coverage.Cell", ("voice", c.VoiceName), ("category", c.Column.Name)) : "";
    public string CellCounts => _cell?.CountsText ?? "";

    /// <summary>One row per character with clips, one column per active category: «R +C» (156 B); shown turned, a row per category (167 A).</summary>
    void BuildCoverage()
    {
        if (!_coverage || _data is not { } data) return;
        var columns = (data.CategoryChoices ?? []).Select(c => new CoverageColumn(c.Id, c.Name)).ToList();
        if (!columns.SequenceEqual(CoverageColumns))
        {
            CoverageColumns.Clear();
            foreach (var column in columns) CoverageColumns.Add(column);
        }
        // R: published clips, real or composed (an approved composed line counts as published); D: doubtful real clips (D240); C: doubtful
        // composed lines. M2: counted in one pass over the clips, by character and category.
        var voices = new HashSet<Guid>();
        var tally = new Dictionary<(Guid Voice, string Category), (int Real, int Doubtful, int Composed)>();
        foreach (var clip in data.Clips)
        {
            if (clip.VoiceId is not { } voice || clip.State == ClipState.Rejected) continue;
            voices.Add(voice);
            if (clip.CategoryId is not { } category) continue;
            var count = tally.GetValueOrDefault((voice, category));
            if (clip.State == ClipState.Published) count.Real++;
            else if (clip.Composed) count.Composed++;
            else count.Doubtful++;
            tally[(voice, category)] = count;
        }
        var wanted = data.Voices.Where(v => Guid.TryParse(v.Id, out var id) && voices.Contains(id)).Select(voice =>
        {
            var id = Guid.Parse(voice.Id);
            return (voice.Id, voice.Name, Counts: columns.Select(column =>
            {
                var (real, doubtful, composed) = tally.GetValueOrDefault((id, column.Id));
                return (Column: column, Real: real, Doubtful: doubtful, Composed: composed);
            }).ToList());
        }).ToList();
        // «clips.changed» comes often: the cells stay (and keep the focus) while their counts do not change.
        var same = CoverageRows.Count == wanted.Count && CoverageRows.Zip(wanted).All(x => x.First.VoiceId == x.Second.Id && x.First.Name == x.Second.Name
            && x.First.Cells.Select(c => (c.Column, c.Real, c.Doubtful, c.Composed)).SequenceEqual(x.Second.Counts));
        if (!same)
        {
            CoverageRows.Clear();
            var most = Math.Max(1, wanted.SelectMany(w => w.Counts).Select(c => c.Real + c.Doubtful + c.Composed).DefaultIfEmpty(0).Max());
            foreach (var (voiceId, name, counts) in wanted)
            {
                var cells = counts.Select(c => new CoverageCell(this, voiceId, name, c.Column, c.Real, c.Doubtful, c.Composed)
                    { Heat = (c.Real + c.Doubtful + c.Composed) / (double)most }).ToList();
                foreach (var cell in cells.Where(c => _cellKey == (c.VoiceId, c.Column.Id))) cell.Keep();
                CoverageRows.Add(new CoverageRow(voiceId, name, cells));
            }
            CoverageCategoryRows.Clear();
            for (var i = 0; i < columns.Count; i++)
                CoverageCategoryRows.Add(new CoverageCategoryRow(columns[i], CoverageRows.Select(r => r.Cells[i]).ToList()));
        }
        var selected = CoverageRows.SelectMany(r => r.Cells).FirstOrDefault(c => _cellKey == (c.VoiceId, c.Column.Id));
        if (selected is null) _cellKey = null;
        ShowCell(selected);
        Raise(nameof(NoCoverage));
        Raise(nameof(CoverageCellsWidth));
    }

    /// <summary>A click on a cell: the right panel lists its clips.</summary>
    public void SelectCell(CoverageCell cell)
    {
        if (ReferenceEquals(cell, _cell)) return;
        foreach (var other in CoverageRows.SelectMany(r => r.Cells).Where(c => c.IsSelected && !ReferenceEquals(c, cell))) other.IsSelected = false;
        _cellKey = (cell.VoiceId, cell.Column.Id);
        ShowCell(cell);
    }

    void ShowCell(CoverageCell? cell)
    {
        if (_cell is not null && cell is not null && (_cell.VoiceId, _cell.Column.Id) != (cell.VoiceId, cell.Column.Id)) Stop();
        _cell = cell;
        var keep = _coverageSelected?.Id;
        var rows = cell is null ? [] : _all.Where(r => r.Dto.VoiceId?.ToString("D") == cell.VoiceId && r.Dto.CategoryId == cell.Column.Id
            && r.Dto.State != ClipState.Rejected).ToList();
        ListSync.Sync(CellClips, rows, r => r.Id, r => r.Id, r => r, (_, _) => { });
        var next = CellClips.FirstOrDefault(r => r.Id == keep) ?? CellClips.FirstOrDefault(r => r.IsComposed && r.Dto.State == ClipState.Pending) ?? CellClips.FirstOrDefault();
        // M2: the same clip after a Reset of the list is told to it again, so it stays chosen there.
        if (ReferenceEquals(next, _coverageSelected)) Raise(nameof(CoverageSelected));
        else CoverageSelected = next;
        foreach (var name in new[] { nameof(HasCell), nameof(CellTitle), nameof(CellCounts) }) Raise(name);
    }

    public ClipRow? CoverageSelected
    {
        get => _coverageSelected;
        set
        {
            if (value is null && _coverageSelected is not null && CellClips.Contains(_coverageSelected)) return;
            if (!Set(ref _coverageSelected, value)) return;
            CoverageError = null;
            if (PlayingId != value?.Id) CoveragePosition = -1;
            CoveragePeaks = null;
            if (value is not null) _ = LoadCoveragePeaksAsync(value);
            foreach (var name in new[] { nameof(HasCoverageSelected), nameof(CoverageJoins), nameof(CoverageLabels), nameof(CoverageDuration), nameof(CoverageIsPlaying),
                         nameof(CoveragePlayIcon), nameof(ShowCoverageDecision) })
                Raise(name);
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public bool HasCoverageSelected => _coverageSelected is not null;
    public IReadOnlyList<long> CoverageJoins => _coverageSelected is { } r ? ClipText.Joins(r.Dto) : [];
    public IReadOnlyList<string> CoverageLabels => _coverageSelected?.Dto.Pieces?.Select(p => p.Text).ToList() ?? [];
    public long CoverageDuration => _coverageSelected?.Dto.DurationMs ?? 0;

    long _coveragePosition = -1;

    /// <summary>The playhead on the coverage view's waveform while its clip plays; -1 hides it.</summary>
    public long CoveragePosition
    {
        get => _coveragePosition;
        private set => Set(ref _coveragePosition, value);
    }
    public bool CoverageIsPlaying => _coverageSelected is { } r && PlayingId == r.Id;
    public Geometry CoveragePlayIcon => CoverageIsPlaying ? Icons.Stop : Icons.Play;

    public IReadOnlyList<float>? CoveragePeaks
    {
        get => _coveragePeaks;
        private set => Set(ref _coveragePeaks, value);
    }

    /// <summary>«Aprobar» and «Rechazar» for the chosen pending composed line of the cell.</summary>
    public bool ShowCoverageDecision => _coverageSelected is { IsComposed: true, Dto.State: ClipState.Pending };
    bool CanDecideCoverage => !_deciding && ShowCoverageDecision && _coverageSelected!.Dto.CategoryId is not null;

    public string? CoverageError
    {
        get => _coverageError;
        private set { Set(ref _coverageError, value); Raise(nameof(HasCoverageError)); }
    }

    public bool HasCoverageError => _coverageError is not null;

    async Task LoadCoveragePeaksAsync(ClipRow row)
    {
        var key = SoundKey(row.Dto);
        if (_peaks.TryGetValue(key, out var known))
        {
            CoveragePeaks = known;
            return;
        }
        try
        {
            var peaks = Peaks(await AudioSource(row.Id, 0, Math.Clamp(row.Dto.DurationMs, 1, 30_000), CancellationToken.None), 160);
            if (_peaks.Count <= 500) _peaks[key] = peaks;
            if (ReferenceEquals(_coverageSelected, row)) CoveragePeaks = peaks;
        }
        catch (HostApiException ex)
        {
            if (ReferenceEquals(_coverageSelected, row)) CoverageError = VoiceText.Error(ex);
        }
    }

    async Task CoverageDecideAsync(bool approve)
    {
        if (!CanDecideCoverage || _coverageSelected is not { } row) return;
        Stop();
        _deciding = true;
        CoverageError = null;
        CommandManager.InvalidateRequerySuggested();
        try
        {
            var clip = row.Dto;
            var change = approve
                ? await _shell.Client.SaveClipAsync(ProjectId, clip.Id, new ClipSaveRequest(0, clip.EndMs, null, [new ClipFragmentRequest(clip.VoiceId, clip.CategoryId)], null))
                : await _shell.Client.RejectClipAsync(ProjectId, clip.Id);
            Apply(Merged(change));
            // Composed lines record no edit: no «Deshacer».
            SetNotice(Loc.Text(approve ? "Clips.Notice.Approved" : "Clips.Notice.Rejected"), null);
        }
        catch (HostApiException ex)
        {
            CoverageError = VoiceText.Error(ex);
            if (ex.Code is ErrorCodes.ClipNotFound or ErrorCodes.ClipChanged) RefreshSoon();
        }
        finally
        {
            _deciding = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    /// <summary>The tab or the page goes away: playback stops; a draft stays for when the Library shows again.</summary>
    public void Leave() => Stop();

    /// <summary>The project is gone (M2: deleted from its own page): nothing more is read or played.</summary>
    public void Close()
    {
        _refreshSoon.Stop();
        _noticeTimer.Stop();
        Stop();
    }

    // ------------------------------------------------------------------ decisions (D112)

    /// <summary>«Aprobar y siguiente», «Guardar cambios» or «Recuperar»: one call; a pending clip moves on to the next one
    /// of the list (D112 point 7). A failure stays at the action with the draft (point 11).</summary>
    public async Task SaveAsync(ClipDetail detail)
    {
        if (detail.Saving) return;
        Stop();
        var index = _selected is null ? -1 : Rows.IndexOf(_selected);
        var below = RowBelow(detail.Row);
        var advance = detail.IsPending;
        var recover = detail.IsRejected;
        var fragments = detail.Fragments.Count;
        var joined = detail.IsJoined;
        // A composed line records no edit, so «Deshacer» has nothing to take back.
        var composed = detail.IsComposed;
        detail.Saving = true;
        detail.SaveError = null;
        try
        {
            var change = recover
                ? await _shell.Client.RecoverClipAsync(ProjectId, detail.Id)
                : await _shell.Client.SaveClipAsync(ProjectId, detail.Id, detail.Request());
            detail.Saving = false;
            ApplyChange(change, advance ? index : -1, detail, below);
            SetNotice(Loc.Text(recover ? "Clips.Notice.Recovered" : fragments > 1 ? "Clips.Notice.Split" : joined ? "Clips.Notice.Joined"
                : advance ? "Clips.Notice.Approved" : "Clips.Notice.Saved"), composed ? null : change.Produced.FirstOrDefault());
        }
        catch (HostApiException ex)
        {
            detail.SetFailure(VoiceText.Error(ex), null, "Clips.Edit.Retry");
            if (ex.Code is ErrorCodes.ClipNotFound or ErrorCodes.ClipChanged) RefreshSoon();
        }
        finally
        {
            detail.Saving = false;
        }
    }

    /// <summary>«Rechazar» (D108): the clip moves to «Rechazados» and the next one is chosen.</summary>
    public async Task RejectAsync(ClipDetail detail)
    {
        if (detail.Saving) return;
        Stop();
        var index = _selected is null ? -1 : Rows.IndexOf(_selected);
        var below = RowBelow(detail.Row);
        detail.Saving = true;
        detail.SaveError = null;
        try
        {
            var change = await _shell.Client.RejectClipAsync(ProjectId, detail.Id);
            detail.Saving = false;
            ApplyChange(change, index, detail, below);
            SetNotice(Loc.Text("Clips.Notice.Rejected"), detail.IsComposed ? null : detail.Id);
        }
        catch (HostApiException ex)
        {
            detail.SetFailure(VoiceText.Error(ex), () => RejectAsync(detail), "Clips.Edit.RetryReject");
            if (ex.Code is ErrorCodes.ClipNotFound or ErrorCodes.ClipChanged) RefreshSoon();
        }
        finally
        {
            detail.Saving = false;
        }
    }

    /// <summary>«Saltar»: the next clip of the list, without changes (a draft asks first).</summary>
    public void Skip(ClipDetail detail)
    {
        if (_selected is null) return;
        var index = Rows.IndexOf(_selected);
        if (index >= 0 && index + 1 < Rows.Count) Selected = Rows[index + 1];
    }

    /// <summary>N2 (156 A): another take of one piece of a stored composed line; the clip may get a new id, which stays chosen.</summary>
    public async Task ChangeTakeAsync(ClipDetail detail, PieceRow row, int take)
    {
        if (detail.Saving) return;
        Stop();
        await SendPiecesAsync(detail, detail.Pieces.Select(p => p.Index == row.Index ? p.RefOf(take) : p.Ref).ToList());
    }

    /// <summary>A stored composed line's pieces as given (another take, or edges by hand); the clip may get a new id, which stays chosen.</summary>
    public async Task SendPiecesAsync(ClipDetail detail, IReadOnlyList<ComposedPieceRef> pieces)
    {
        if (detail.Saving || !ReferenceEquals(Detail, detail)) return;
        Stop();
        detail.Saving = true;
        detail.Error = null;
        try
        {
            // The montage comes back as a new clip with new piece rows: the open «Bordes» stay open, in the same view.
            var open = detail.OpenEdges();
            var change = await _shell.Client.SetComposedPiecesAsync(ProjectId, detail.Id, new ComposedPiecesRequest(pieces));
            detail.Saving = false;
            ApplyChange(change, -1, detail);
            if (Detail is { IsComposed: true } shown) shown.RestoreEdges(open);
        }
        catch (HostApiException ex)
        {
            detail.Error = VoiceText.Error(ex);
            if (ex.Code is ErrorCodes.ClipNotFound or ErrorCodes.ClipChanged) RefreshSoon();
        }
        finally
        {
            detail.Saving = false;
        }
    }

    /// <summary>«Ajustar en el Compositor» (156 A): the Compositor tab with the clip's character and pieces in its editor.</summary>
    public Task AdjustAsync(ClipDto clip)
    {
        Stop();
        return _project.Composer.OpenClipAsync(clip);
    }

    /// <summary>«Deshacer» of the last saved change of a clip (D112 point 10).</summary>
    public async Task UndoAsync(string clipId)
    {
        // The notice's «Deshacer» while another clip has a draft asks first (review 2).
        if (Detail is { Dirty: true } && !await _shell.Dialogs.ConfirmAsync(_shell, Loc.Text("Clips.Discard.Caption"), Loc.Text("Clips.Discard.Question"),
                Loc.Text("Clips.Discard.Consequence"), Loc.Text("Clips.Discard.Action"), true, () => Task.CompletedTask, Loc.Text("Clips.Discard.Keep")))
            return;
        Stop();
        var from = Detail;
        try
        {
            var change = await _shell.Client.UndoClipAsync(ProjectId, clipId);
            ApplyChange(change, -1, from);
            SetNotice(Loc.Text("Clips.Notice.Undone"), null);
        }
        catch (HostApiException ex)
        {
            if (Detail is { } detail) detail.SetFailure(VoiceText.Error(ex), () => UndoAsync(clipId), "Clips.Edit.RetryUndo");
            else _shell.ShowError(ex);
        }
    }

    /// <summary>Shows what a decision left at once, without waiting for «clips.changed»: after a pending clip the next
    /// one of the list (the clip at the same place, now that it left the filter), otherwise the first clip produced. 227 A: in an order
    /// the decision can change, the next is <paramref name="below"/>, the clip that was below the decided one, wherever it goes; taken
    /// before asking, since the Library can be read again, with the decided clip already in its new place, before the answer
    /// arrives.</summary>
    void ApplyChange(ClipChangeDto change, int advanceFrom, ClipDetail? from, ClipRow? below = null)
    {
        // The user moved to another clip while it was stored: that editor and its draft stay (review 2).
        var stayed = ReferenceEquals(Detail, from);
        _choosing = true;
        try
        {
            if (stayed && Detail is { } current) current.Reset();
            Apply(Merged(change));
            if (!stayed) return;
            ClipRow? target = null;
            if (advanceFrom >= 0)
            {
                var produced = change.Produced.ToHashSet();
                var still = Rows.Where(r => produced.Contains(r.Id)).ToList();
                target = below is not null && !produced.Contains(below.Id) && Rows.Contains(below) ? below
                    : still.Count > 0
                    ? Rows.ElementAtOrDefault(Rows.IndexOf(still[^1]) + 1) ?? still[^1]
                    : Rows.ElementAtOrDefault(Math.Min(advanceFrom, Rows.Count - 1));
            }
            else
            {
                target = change.Produced.Select(id => Rows.FirstOrDefault(r => r.Id == id)).FirstOrDefault(r => r is not null);
            }
            if (target is not null) Choose(target);
        }
        finally
        {
            _choosing = false;
        }
    }

    /// <summary>The note under the table after a decision, with «Deshacer» (73, case 3).</summary>
    public string? Notice => _notice;
    public bool HasNotice => _notice is not null;
    public bool NoticeCanUndo => _noticeUndo is not null;

    void SetNotice(string? text, string? undo)
    {
        _notice = text;
        _noticeUndo = undo;
        Raise(nameof(Notice));
        Raise(nameof(HasNotice));
        Raise(nameof(NoticeCanUndo));
        _noticeTimer.Stop();
        if (text is not null) _noticeTimer.Start();
    }

    // ------------------------------------------------------------------ refresh

    /// <summary>«clips.changed»: at most one refresh every 600 ms while files are extracted and translated.</summary>
    public void RefreshSoon()
    {
        _forced = true;
        if (!_refreshSoon.IsEnabled) _refreshSoon.Start();
    }

    /// <summary>D231: «clips.changed» reads the Library again only when what it says is not shown yet (a decision's answer already holds
    /// its own).</summary>
    public void OnClipsChanged(long? revision)
    {
        if (revision is not { } heard)
        {
            RefreshSoon();
            return;
        }
        _awaited = Math.Max(_awaited, heard);
        if (_awaited > _revision && !_refreshSoon.IsEnabled) _refreshSoon.Start();
    }

    /// <summary>D231: a decision's answer as the whole Library: a partial one (the decision kept the same clips) puts its clips in place of
    /// the shown ones. Its revision counts only when no other change came between, so another change is still read.</summary>
    public ClipLibraryDto Merged(ClipChangeDto change)
    {
        if (!change.Partial || _data is null) return change.Library;
        var fresh = change.Library.Clips.ToDictionary(c => c.Id);
        var clips = _all.Select(r => fresh.GetValueOrDefault(r.Id) ?? r.Dto).ToList();
        var revision = change.Library.Revision == _revision + 1 ? change.Library.Revision : _revision;
        return change.Library with { Clips = clips, Revision = revision };
    }

    /// <summary>Reads the whole Library (a tab that opens, a forced refresh), and the chosen clip's level again, since «Igualar el
    /// volumen de los clips» is changed in other tabs (D251).</summary>
    public Task RefreshAsync()
    {
        if (Detail is { } detail && Visible) _ = LoadLevelAsync(detail);
        return ReadAsync(whole: true);
    }

    /// <summary>M2: reads the Library from the Host; calls that arrive while one runs are folded into one more. Once a Library shows,
    /// a read that is not <paramref name="whole"/> asks only for what changed since its revision.</summary>
    async Task ReadAsync(bool whole)
    {
        if (whole) _wantWhole = true;
        if (_refreshing)
        {
            _refreshAgain = true;
            return;
        }
        _refreshing = true;
        try
        {
            do
            {
                _refreshAgain = false;
                if (_project.Closed) return;
                if (_wantWhole || _data is null)
                {
                    _wantWhole = false;
                    var clicks = _orderClicks;
                    var read = await _shell.Client.ClipsAsync(ProjectId);
                    // 227 A: the project's order comes with a whole read (the tab shown, the project opened).
                    TakeOrder(read.Order, clicks);
                    Apply(read);
                    continue;
                }
                if (_awaited <= _revision) continue;
                var since = _revision;
                var answer = await _shell.Client.ClipsSinceAsync(ProjectId, since);
                if (!answer.Partial) Apply(answer);
                // A decision's answer moved the shown Library meanwhile: what changed is read again from there.
                else if (_revision != since) _refreshAgain = true;
                else Apply(MergedSince(answer));
            } while (_refreshAgain);
        }
        catch (HostApiException ex) when (ex.Code is ErrorCodes.ProjectNotFound or ErrorCodes.LibraryRootUnavailable)
        {
        }
        catch (HostApiException ex)
        {
            _shell.ShowError(ex);
        }
        finally
        {
            _refreshing = false;
        }
    }

    /// <summary>M2: a read «since» the shown revision as the whole Library, in time linear in the rows. A shown clip keeps its place
    /// when it comes again; a real one of a changed file, a clip named as changed and, after a change of the composed lines, a
    /// composed one that did not come again are gone; new real clips go first (they are the newest, in the answer's order) and new
    /// composed ones last, as a whole read orders them.</summary>
    ClipLibraryDto MergedSince(ClipLibraryDto answer)
    {
        var fresh = new Dictionary<string, ClipDto>(answer.Clips.Count, StringComparer.Ordinal);
        foreach (var clip in answer.Clips) fresh.TryAdd(clip.Id, clip);
        var items = answer.ChangedItems is { Count: > 0 } changedItems ? new HashSet<Guid>(changedItems) : null;
        var named = answer.ChangedClips is { Count: > 0 } changedClips ? new HashSet<string>(changedClips, StringComparer.Ordinal) : null;
        var clips = new List<ClipDto>(_all.Count + answer.Clips.Count);
        foreach (var clip in answer.Clips)
            if (!clip.Composed && !_byId.ContainsKey(clip.Id)) clips.Add(clip);
        foreach (var row in _all)
        {
            var shown = row.Dto;
            if (fresh.TryGetValue(shown.Id, out var now)) clips.Add(now);
            else if (named?.Contains(shown.Id) == true) continue;
            else if (shown.Composed ? answer.ChangedComposed : items?.Contains(shown.ItemId) == true) continue;
            else clips.Add(shown);
        }
        foreach (var clip in answer.Clips)
            if (clip.Composed && !_byId.ContainsKey(clip.Id)) clips.Add(clip);
        return answer with { Clips = clips, Partial = false, ChangedItems = null, ChangedClips = null, ChangedComposed = false };
    }

    /// <summary>Shows the Host's clips: rows that stay are updated in place, so the selection and the
    /// scroll position stay; a draft stays too.</summary>
    public void Apply(ClipLibraryDto data)
    {
        _data = data;
        _revision = data.Revision;
        var byId = new Dictionary<string, ClipRow>(_byId, StringComparer.Ordinal);
        _all.Clear();
        _byId.Clear();
        foreach (var clip in data.Clips)
        {
            if (byId.TryGetValue(clip.Id, out var row)) row.Update(clip);
            else
            {
                row = new ClipRow(this, clip);
                row.Update(clip);
            }
            // A clip listed twice keeps one row.
            if (!_byId.TryAdd(clip.Id, row)) continue;
            _all.Add(row);
        }
        if (PlayingId is not null && !_byId.ContainsKey(PlayingId) && Detail?.EditorKey != PlayingId) Stop();
        RebuildOptions(data);
        var choosing = _choosing;
        _choosing = true;
        try { Filter(read: true); }
        finally { _choosing = choosing; }
        if (Detail is { } detail && _byId.TryGetValue(detail.Row.Id, out var listed) && ReferenceEquals(listed, detail.Row)) detail.Update(detail.Row);
        BuildCoverage();
        BuildCategoryGrid();
        // The tab just showed: the chosen clip's waveform is read now.
        if (Visible && Detail is { Peaks: null } shown) _ = LoadPeaksAsync(shown);
        foreach (var name in new[] { nameof(Loaded), nameof(IsEmpty), nameof(HasClips), nameof(NoMatches), nameof(ShowSearchAll), nameof(Total), nameof(AllText),
                     nameof(PublishedText), nameof(PendingText), nameof(RejectedText), nameof(ComposedText), nameof(ShowComposedFilter), nameof(HasDue), nameof(DueText), nameof(IsReclassifying), nameof(ReclassifyingText) })
            Raise(name);
        CommandManager.InvalidateRequerySuggested();
        _project.OnLibraryChanged();
        ShowPlace();
    }

    protected override void OnLanguageChanged()
    {
        foreach (var row in _all) row.Relocalize();
        foreach (var option in Characters.Concat(Categories).Concat(Kinds).Concat(Reasons)) option.Relocalize();
        Detail?.Relocalize();
        foreach (var cell in CoverageRows.SelectMany(r => r.Cells)) cell.Relocalize();
        foreach (var cell in CategoryGrid) cell.Relocalize();
        foreach (var header in Headers) header.Refresh();
        // Sounds without words are ordered by their name, which the language changes.
        if (_order.Column == LibraryColumns.Clip) Filter();
        base.OnLanguageChanged();
    }
}
