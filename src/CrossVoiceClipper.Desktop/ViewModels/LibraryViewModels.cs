using System.Collections.ObjectModel;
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
    public static string Reason(string reason) => Loc.Text(reason switch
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
        _ => "Clips.Reason.Other",
    });

    public static string MainReason(ClipDto clip) => clip.State != ClipState.Pending ? "" : clip.Reasons.Count > 0 ? Reason(clip.Reasons[0]) : Loc.Text("Clips.Reason.Other");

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
    }

    public ClipDto Dto { get; private set; }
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
    public string PlainCategory => Loc.Text(ClipText.Retired(Dto) ? "Clips.RetiredCategory" : "Clips.Filter.NoCategory");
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

    /// <summary>The words the search looks in: the text and the translation (71 A).</summary>
    public string Searchable { get; private set; } = "";

    public void Update(ClipDto dto)
    {
        // A record compares its reasons by reference; every refresh brings a new list (review 7).
        if (dto with { Reasons = Dto.Reasons } == Dto && dto.Reasons.SequenceEqual(Dto.Reasons) && Searchable.Length > 0) return;
        Dto = dto;
        Searchable = ClipText.Plain($"{dto.Text} {dto.Translation}");
        Raise(string.Empty);
    }

    public void Relocalize() => Raise(string.Empty);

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
public sealed class ClipDetail : ObservableObject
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
    long _playedFrom;

    public ClipDetail(LibraryViewModel owner, ClipRow row)
    {
        _owner = owner;
        Row = row;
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
        // S9: «Reintentar» repeats what failed: a rejection or an undo, not a save (a save approved a pending clip).
        RetryCommand = new RelayCommand(() => _ = (_retry ?? (() => _owner.SaveAsync(this)))(), () => !_saving);
        DiscardCommand = new RelayCommand(Reset);
        Reset();
    }

    public ClipRow Row { get; private set; }
    ClipDto Dto => Row.Dto;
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
    public ICommand RetryCommand { get; }
    public ICommand DiscardCommand { get; }

    /// <summary>«S01E01 · 04:18–04:21 · 2,9 s · Clasificado por Qwen 3.5 4B».</summary>
    public string Meta => string.Join(" · ", [ClipText.Range(Dto), VoiceText.Seconds(Dto.DurationMs),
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
    public string PeaksKey => UsesMaster ? Dto.Id : $"{Dto.ItemId:N}:{_viewStart}:{_viewEnd}";

    public long RangeStart
    {
        get => _start - _viewStart;
        set
        {
            var start = Math.Clamp(_viewStart + value, 0, _end - MinFragmentMs);
            if (start == _start) return;
            _start = start;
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
            _end = end;
            Rebuild();
        }
    }

    public long OriginalStart => Dto.StartMs - _viewStart;
    public long OriginalEnd => Dto.EndMs - _viewStart;
    public long Origin => Dto.StartMs - _viewStart;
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
        set => Set(ref _position, Math.Clamp(value, 0, ViewDuration));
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
            if (IsRejected || _saving) return "";
            if (Fragments.Any(f => f.VoiceId is null)) return Loc.Text(IsSound ? "Clips.Edit.HintWho" : "Clips.Edit.HintVoice");
            if (Fragments.Any(f => f.CategoryId is null)) return Loc.Text("Clips.Edit.HintCategory");
            if (_owner.Data?.MaxClipMs is > 0 and var max && Fragments.Any(f => f.End - f.Start > max))
                return Loc.Format("Clips.Edit.HintTooLong", ("seconds", (max / 1000.0).ToString("N0", Loc.Instance.Culture)));
            return "";
        }
    }

    public bool HasHint => Hint.Length > 0;
    bool Valid => Hint.Length == 0;

    bool CanMain => !_saving && (IsRejected || (Valid && (IsPending || Dirty)));

    public string MainText => IsRejected ? Loc.Text("Clips.Edit.Recover")
        : IsPublished ? Loc.Text("Clips.Edit.SaveChanges")
        : _cuts.Count > 0 ? Loc.Format("Clips.Edit.ApproveFragments", ("count", (_cuts.Count + 1).ToString(CultureInfo.CurrentCulture)))
        : Loc.Text("Clips.Edit.ApproveNext");
    public Geometry MainIcon => IsRejected ? Icons.Undo : Icons.Check;
    public bool ShowSkip => IsPending;
    public bool ShowReject => !IsRejected;
    public bool ShowEditing => !IsRejected;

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
    public ClipSaveRequest Request() => new(_start, _end, _cuts.Count == 0 ? null : _cuts.ToList(),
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
        _playedFrom = Dto.StartMs;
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
                     nameof(OriginalStart), nameof(OriginalEnd), nameof(Origin), nameof(CutMarks) })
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

    void Play()
    {
        if (IsPlaying)
        {
            _owner.Stop();
            return;
        }
        Error = null;
        if (!_context && !AudioChanged)
        {
            // The clip as it is: its master, as the table plays it.
            _playedFrom = _viewStart;
            _owner.Toggle(Row);
            return;
        }
        // The draft or the context: the audio copy, from the playhead when it was moved, to the end of the clip (or
        // of what is shown when the playhead is past it).
        var at = _viewStart + _position;
        var from = at >= _viewStart && at < _viewEnd && at != Dto.StartMs ? at : _start;
        var to = from < _end ? _end : _viewEnd;
        _playedFrom = from;
        _owner.PlaySource(this, from, to);
    }

    /// <summary>The player's position: absolute in the copy for the copy, from the master's start for the master.</summary>
    public void Playhead(long positionMs, bool fromCopy) => Position = (fromCopy ? positionMs : Dto.StartMs + positionMs) - _viewStart;

    /// <summary>Playback ended or stopped: the playhead goes back to where it started.</summary>
    public void Played() => Position = _playedFrom - _viewStart;

    // ------------------------------------------------------------------ refresh

    /// <summary>The Host's data changed: a clip without a draft follows it; a draft stays (a save then says the clip
    /// changed, D112 point 11).</summary>
    public void Update(ClipRow row)
    {
        var dirty = Dirty;
        Row = row;
        if (!dirty && (_start != Dto.StartMs || _end != Dto.EndMs || Fragments.Count != 1
            || _initialVoice != NormalVoice() || _initialCategory != NormalCategory())) Reset();
        Raise(string.Empty);
    }

    public void Relocalize()
    {
        foreach (var fragment in Fragments) fragment.Relocalize();
        Raise(string.Empty);
    }

    public void RefreshPlaying()
    {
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

public enum ClipStateFilter { All, Published, Pending, Rejected }

/// <summary>The project's Library (S5, screen 62 A; S7, screen 71 A): its clips filtered by state, character,
/// category, kind and a search, played from their masters, and the chosen clip in the editor (D106, D108–D113).</summary>
public sealed class LibraryViewModel : ObservableObject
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
    bool _refreshing;
    bool _refreshAgain;
    ClipStateFilter _state;
    FilterOption _character;
    FilterOption _category;
    FilterOption _kind;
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
        _character = new FilterOption(null, "Clips.Filter.AllCharacters", null);
        _category = new FilterOption(null, "Clips.Filter.AllCategories", null);
        Characters = [_character];
        Categories = [_category];
        Kinds = [new FilterOption(null, "Clips.Filter.AllKinds", null), new FilterOption(Speech, "Clips.Filter.Speech", null), new FilterOption(Sounds, "Clips.Filter.Sounds", null)];
        _kind = Kinds[0];
        ShowExtractionCommand = new RelayCommand(() => project.IsExtractionTab = true);
        SearchAllCommand = new RelayCommand(() => SetState(ClipStateFilter.All));
        ClearSearchCommand = new RelayCommand(() => Search = "");
        ReclassifyCommand = new RelayCommand(() => _ = ReclassifyAsync(), () => _data is { Due: > 0, Reclassifying: null });
        ReextractCommand = new RelayCommand(() => _ = ReextractAsync(), () => _data is { Clips.Count: > 0 });
        NoticeUndoCommand = new RelayCommand(() => { if (_noticeUndo is { } id) _ = UndoAsync(id); }, () => _noticeUndo is not null);
        _player.Ended += () => SetPlaying(null);
        _player.Failed += ex =>
        {
            SetPlaying(null);
            if (Detail is { } detail) detail.Error = ErrorText(ex);
            if (ex is HostApiException { Code: ErrorCodes.ClipNotFound }) RefreshSoon();
        };
        _refreshSoon = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        _refreshSoon.Tick += async (_, _) => { _refreshSoon.Stop(); await RefreshAsync(); };
        _playhead = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
        _playhead.Tick += (_, _) => { if (Detail is { IsPlaying: true } detail) detail.Playhead(_player.PositionMs, PlayingId == detail.EditorKey); };
        _noticeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
        _noticeTimer.Tick += (_, _) => { _noticeTimer.Stop(); SetNotice(null, null); };
    }

    public Guid ProjectId => _project.Item.Id;
    public ClipLibraryDto? Data => _data;

    /// <summary>Where a clip's samples come from: the Host's 48 kHz mono 16-bit pieces (at most 30 s each).
    /// The off-screen renders give synthetic ones.</summary>
    public Func<string, long, long, CancellationToken, Task<byte[]>> AudioSource { get; set; }

    /// <summary>Where the audio copy's samples come from (context, a draft, D112 point 2): S4's exact pieces.</summary>
    public Func<Guid, long, long, CancellationToken, Task<byte[]>> CopyAudio { get; set; }

    public ObservableCollection<ClipRow> Rows { get; } = [];
    public ObservableCollection<FilterOption> Characters { get; private set; }
    public ObservableCollection<FilterOption> Categories { get; private set; }
    public IReadOnlyList<FilterOption> Kinds { get; }
    public ICommand ShowExtractionCommand { get; }
    public ICommand SearchAllCommand { get; }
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

    void SetState(ClipStateFilter state)
    {
        if (_state == state) return;
        _state = state;
        Raise(nameof(IsAll));
        Raise(nameof(IsPublished));
        Raise(nameof(IsPending));
        Raise(nameof(IsRejected));
        Filter();
    }

    // A list's ItemsSource change sets its selection to null for a moment: that is not a choice.
    public FilterOption? Character
    {
        get => _character;
        set { if (value is not null && Set(ref _character, value)) Filter(); }
    }

    public FilterOption? Category
    {
        get => _category;
        set { if (value is not null && Set(ref _category, value)) Filter(); }
    }

    public FilterOption? Kind
    {
        get => _kind;
        set { if (value is not null && Set(ref _kind, value)) Filter(); }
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
            && (_plainSearch.Length == 0 || row.Searchable.Contains(_plainSearch, StringComparison.Ordinal));
    }

    void Filter()
    {
        var shown = _all.Where(Matches).ToList();
        ListSync.Sync(Rows, shown, r => r.Id, r => r.Id, r => r, (_, _) => { });
        // A draft stays in the editor even when a filter, the search or a refresh takes its clip out of the list
        // (D112 point 11, review 2); a save then says what changed.
        if ((_selected is null || !Rows.Contains(_selected)) && _detail is not { Dirty: true }) Choose(Rows.FirstOrDefault());
        Raise(nameof(NoMatches));
        Raise(nameof(ShowSearchAll));
    }

    /// <summary>The character and category choices follow the clips; a choice that still exists stays.</summary>
    void RebuildOptions(ClipLibraryDto data)
    {
        var characters = data.Voices.Select(v => (v.Id, v.Name)).ToList();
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
        // Categories still in the template by name; every removed one is one choice, «Categoría retirada»
        // (review 2), and «Sin categoría» is for clips without one.
        var categories = data.Categories.Where(c => c.Name.Length > 0 && data.Clips.Any(clip => clip.CategoryId == c.Id && clip.CategoryName is not null))
            .Select(c => (c.Id, c.Name)).ToList();
        if (data.Clips.Any(ClipText.Retired)) categories.Add((RetiredCategory, ""));
        if (data.Clips.Any(c => c.CategoryId is null)) categories.Add((NoCategory, ""));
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
            if (value is not null && Visible)
            {
                _ = LoadPeaksAsync(value);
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
        if (!detail.Dirty && ReferenceEquals(detail, Detail) && !_choosing && _selected is not null && !Rows.Contains(_selected))
            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                if (ReferenceEquals(Detail, detail) && !detail.Dirty && _selected is not null && !Rows.Contains(_selected)) Choose(Rows.FirstOrDefault());
            });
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
            _loading.Remove(key);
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
            if (_peaks.ContainsKey(row.Id) || !_loading.Add(row.Id)) continue;
            var id = row.Id;
            var duration = Math.Clamp(row.Dto.DurationMs, 1, 30_000);
            _ = Task.Run(async () =>
            {
                try
                {
                    var peaks = Peaks(await AudioSource(id, 0, duration, CancellationToken.None), 160);
                    Application.Current?.Dispatcher.BeginInvoke(() => { if (_peaks.Count <= 500) _peaks[id] = peaks; });
                }
                catch (HostApiException) { }
                finally { Application.Current?.Dispatcher.BeginInvoke(() => _loading.Remove(id)); }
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

    /// <summary>The editor plays the audio copy: the draft, or from the playhead with context (D112 point 2).</summary>
    public void PlaySource(ClipDetail detail, long from, long to)
    {
        Stop();
        var item = detail.ItemId;
        SetPlaying(detail.EditorKey);
        _player.Play((start, length, stop) => CopyAudio(item, start, length, stop), from, to);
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
        foreach (var row in _all) row.RefreshPlaying();
        Detail?.RefreshPlaying();
        if (id is null && was is not null) Detail?.Played();
        if (id is null) _playhead.Stop();
        else _playhead.Start();
    }

    /// <summary>The tab or the page goes away: playback stops; a draft stays for when the Library shows again.</summary>
    public void Leave() => Stop();

    // ------------------------------------------------------------------ decisions (D112)

    /// <summary>«Aprobar y siguiente», «Guardar cambios» or «Recuperar»: one call; a pending clip moves on to the next one
    /// of the list (D112 point 7). A failure stays at the action with the draft (point 11).</summary>
    public async Task SaveAsync(ClipDetail detail)
    {
        if (detail.Saving) return;
        Stop();
        var index = _selected is null ? -1 : Rows.IndexOf(_selected);
        var advance = detail.IsPending;
        var recover = detail.IsRejected;
        var fragments = detail.Fragments.Count;
        var joined = detail.IsJoined;
        detail.Saving = true;
        detail.SaveError = null;
        try
        {
            var change = recover
                ? await _shell.Client.RecoverClipAsync(ProjectId, detail.Id)
                : await _shell.Client.SaveClipAsync(ProjectId, detail.Id, detail.Request());
            ApplyChange(change, advance ? index : -1, detail);
            SetNotice(Loc.Text(recover ? "Clips.Notice.Recovered" : fragments > 1 ? "Clips.Notice.Split" : joined ? "Clips.Notice.Joined"
                : advance ? "Clips.Notice.Approved" : "Clips.Notice.Saved"), change.Produced.FirstOrDefault());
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
        detail.Saving = true;
        detail.SaveError = null;
        try
        {
            var change = await _shell.Client.RejectClipAsync(ProjectId, detail.Id);
            ApplyChange(change, index, detail);
            SetNotice(Loc.Text("Clips.Notice.Rejected"), detail.Id);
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
    /// one of the list (the clip at the same place, now that it left the filter), otherwise the first clip produced.</summary>
    void ApplyChange(ClipChangeDto change, int advanceFrom, ClipDetail? from)
    {
        // The user moved to another clip while it was stored: that editor and its draft stay (review 2).
        var stayed = ReferenceEquals(Detail, from);
        _choosing = true;
        try
        {
            if (stayed && Detail is { } current) current.Reset();
            Apply(change.Library);
            if (!stayed) return;
            ClipRow? target = null;
            if (advanceFrom >= 0)
            {
                var produced = change.Produced.ToHashSet();
                var still = Rows.Where(r => produced.Contains(r.Id)).ToList();
                target = still.Count > 0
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
        if (!_refreshSoon.IsEnabled) _refreshSoon.Start();
    }

    public async Task RefreshAsync()
    {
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
                Apply(await _shell.Client.ClipsAsync(ProjectId));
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

    /// <summary>Shows the Host's clips: rows that stay are updated in place, so the selection and the
    /// scroll position stay; a draft stays too.</summary>
    public void Apply(ClipLibraryDto data)
    {
        _data = data;
        var byId = _all.ToDictionary(r => r.Id);
        _all.Clear();
        foreach (var clip in data.Clips)
        {
            if (byId.TryGetValue(clip.Id, out var row)) row.Update(clip);
            else
            {
                row = new ClipRow(this, clip);
                row.Update(clip);
            }
            _all.Add(row);
        }
        if (PlayingId is not null && _all.All(r => r.Id != PlayingId && Detail?.EditorKey != PlayingId)) Stop();
        RebuildOptions(data);
        var choosing = _choosing;
        _choosing = true;
        try { Filter(); }
        finally { _choosing = choosing; }
        if (Detail is { } detail && _all.Contains(detail.Row)) detail.Update(detail.Row);
        // The tab just showed: the chosen clip's waveform is read now.
        if (Visible && Detail is { Peaks: null } shown) _ = LoadPeaksAsync(shown);
        foreach (var name in new[] { nameof(Loaded), nameof(IsEmpty), nameof(HasClips), nameof(NoMatches), nameof(ShowSearchAll), nameof(Total), nameof(AllText),
                     nameof(PublishedText), nameof(PendingText), nameof(RejectedText), nameof(HasDue), nameof(DueText), nameof(IsReclassifying), nameof(ReclassifyingText) })
            Raise(name);
        CommandManager.InvalidateRequerySuggested();
        _project.OnLibraryChanged();
    }

    protected override void OnLanguageChanged()
    {
        foreach (var row in _all) row.Relocalize();
        foreach (var option in Characters.Concat(Categories).Concat(Kinds)) option.Relocalize();
        Detail?.Relocalize();
        base.OnLanguageChanged();
    }
}
