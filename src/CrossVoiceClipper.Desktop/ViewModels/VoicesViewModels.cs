using System.Collections.ObjectModel;
using System.IO;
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

/// <summary>Texts shared by the Voices tab (S4, screens 51 A and 52 A).</summary>
public static class VoiceText
{
    /// <summary>The name codes a name field shows at the field (sheet case 8).</summary>
    public static readonly HashSet<string> NameCodes = [ErrorCodes.VoiceNameEmpty, ErrorCodes.VoiceNameTooLong, ErrorCodes.VoiceNameInvalid, ErrorCodes.VoiceNameTaken];

    /// <summary>«2,8 s».</summary>
    public static string Seconds(long ms) => Loc.Format("Voices.Seconds", ("n", (ms / 1000.0).ToString("N1", Loc.Instance.Culture)));

    /// <summary>Whole minutes, at least one: «7».</summary>
    public static string Minutes(long ms) => Math.Max(1, (int)Math.Round(ms / 60000.0)).ToString("N0", Loc.Instance.Culture);

    /// <summary>«11 min», «1 h 05 min», or «0 min» for nothing.</summary>
    public static string Duration(long ms) => ms <= 0 ? Loc.Format("Sources.Duration.Minutes", ("minutes", 0)) : SourceText.Total(ms);

    /// <summary>A step of the strictness scale (D88), as Settings names it.</summary>
    public static string StepLabel(string key) => Loc.Text(key switch
    {
        "veryLenient" => "Settings.Voices.VeryLenient",
        "lenient" => "Settings.Voices.Lenient",
        "strict" => "Settings.Voices.Strict",
        "veryStrict" => "Settings.Voices.VeryStrict",
        _ => "Settings.Voices.Normal",
    });

    /// <summary>A character's strictness inside a line: «exigencia normal», «exigencia personalizada».</summary>
    public static string StepLower(VoiceStrictnessDto strictness) => Loc.Text(VoiceStrictness.Match(strictness.MinSimilarity, strictness.Margin)?.Key switch
    {
        "veryLenient" => "Voices.Step.VeryLenient",
        "lenient" => "Voices.Step.Lenient",
        "normal" => "Voices.Step.Normal",
        "strict" => "Voices.Step.Strict",
        "veryStrict" => "Voices.Step.VeryStrict",
        _ => "Voices.Step.Custom",
    });

    public static string Error(HostApiException ex) => Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);

    /// <summary>A name error at its field: the help sentence alone for the name codes.</summary>
    public static string NameError(HostApiException ex) => NameCodes.Contains(ex.Code) ? Display.ErrorHelp(ex.Code, ex.Error.Args) : Error(ex);

    /// <summary>D314: a character that needs no more answers; one with a whole source of theirs counts.</summary>
    public static bool HasEnough(VoiceDto? voice) => voice is { Enough: >= VoiceEnough.Settled } or { State: VoiceState.AnsweredOnly };

    /// <summary>D314: a character's bar of steps, one per reference it needs at least: green once it needs no more.</summary>
    public static IReadOnlyList<Brush> StepBrushes(VoiceDto? voice, int total) => HasEnough(voice)
        ? [.. Enumerable.Repeat(BrushOf("Clipper.Active"), total)]
        : [.. Enumerable.Range(0, total).Select(i => BrushOf(i < (voice?.References ?? 0) ? "Clipper.Accent" : "Clipper.Border"))];

    public static Brush BrushOf(string key) => (Brush)Application.Current.FindResource(key);
}

/// <summary>The custom strictness range (D88) as whole percentages, for the sliders of Settings and of a
/// character. Read by x:Static, so a slider has its range before its value is bound.</summary>
public static class StrictnessRange
{
    public static double SimilarityLow => Math.Round(ProcessingLimits.MinSimilarityLow * 100);
    public static double SimilarityHigh => Math.Round(ProcessingLimits.MinSimilarityHigh * 100);
    public static double MarginLow => Math.Round(ProcessingLimits.MarginLow * 100);
    public static double MarginHigh => Math.Round(ProcessingLimits.MarginHigh * 100);
}

/// <summary>An <see cref="ObservableCollection{T}"/> whose rows can be replaced all at once with a single Reset notice (M2): a list of
/// 70,000 clips that changes filter is laid out once, not once per row added or removed.</summary>
public sealed class ResettableCollection<T> : ObservableCollection<T>
{
    public ResettableCollection() { }

    public ResettableCollection(IEnumerable<T> items) : base(items) { }

    /// <summary>The rows become <paramref name="items"/>, announced as one Reset.</summary>
    public void ReplaceAll(IEnumerable<T> items)
    {
        CheckReentrancy();
        Items.Clear();
        if (Items is List<T> list) list.AddRange(items);
        else foreach (var item in items) Items.Add(item);
        OnPropertyChanged(new System.ComponentModel.PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new System.ComponentModel.PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Reset));
    }
}

/// <summary>Keeps a list's rows in step with new data by key: rows that stay are updated in place (so
/// their focus, open fields and scroll position stay), new ones are inserted and gone ones removed.
/// M2: it works in time linear in the rows. When much changes (more than <see cref="MaxSteps"/> rows come or go, or the rows that
/// stay change their order), a <see cref="ResettableCollection{T}"/> takes the new rows in one Reset instead.</summary>
static class ListSync
{
    /// <summary>Inserts and removals beyond which one Reset is cheaper than a notice per row.</summary>
    public const int MaxSteps = 64;

    public static void Sync<TRow, TItem, TKey>(ObservableCollection<TRow> rows, IReadOnlyList<TItem> items, Func<TRow, TKey> rowKey, Func<TItem, TKey> itemKey,
        Func<TItem, TRow> create, Action<TRow, TItem> update) where TKey : notnull
    {
        var comparer = EqualityComparer<TKey>.Default;
        var wanted = new Dictionary<TKey, int>(items.Count);
        var unique = true;
        for (var i = 0; i < items.Count && unique; i++) unique = wanted.TryAdd(itemKey(items[i]), i);
        if (!unique)
        {
            // Two items with one key cannot be matched by a dictionary: the step by step way, as before M2.
            var keys = items.Select(itemKey).ToHashSet();
            for (var i = rows.Count - 1; i >= 0; i--)
                if (!keys.Contains(rowKey(rows[i]))) rows.RemoveAt(i);
            Move(rows, items, rowKey, itemKey, create, update);
            return;
        }
        var current = new Dictionary<TKey, TRow>(rows.Count);
        var removals = 0;
        var reordered = false;
        var last = -1;
        foreach (var row in rows)
        {
            var key = rowKey(row);
            if (!wanted.TryGetValue(key, out var at) || !current.TryAdd(key, row))
            {
                removals++;
                continue;
            }
            // The rows that stay keep their order when their places in the items only grow.
            if (at < last) reordered = true;
            last = at;
        }
        var inserts = items.Count - current.Count;
        var resettable = rows as ResettableCollection<TRow>;
        if (resettable is not null && (reordered || removals + inserts > MaxSteps) || reordered && rows.Count > MaxSteps)
        {
            var next = new List<TRow>(items.Count);
            foreach (var item in items)
            {
                if (current.TryGetValue(itemKey(item), out var row))
                {
                    update(row, item);
                    next.Add(row);
                }
                else next.Add(create(item));
            }
            if (resettable is not null) resettable.ReplaceAll(next);
            else
            {
                // A long plain list in another order: emptied and filled again, still linear.
                rows.Clear();
                foreach (var row in next) rows.Add(row);
            }
            return;
        }
        if (removals > 0)
        {
            // A row whose key goes, or a second row with a key that stays, leaves.
            for (var i = rows.Count - 1; i >= 0; i--)
                if (!current.TryGetValue(rowKey(rows[i]), out var kept) || !ReferenceEquals(kept, rows[i])) rows.RemoveAt(i);
        }
        if (!reordered)
        {
            // The rows left are the items' survivors in their order: one pass inserts the new ones between them.
            for (var i = 0; i < items.Count; i++)
            {
                if (i < rows.Count && comparer.Equals(rowKey(rows[i]), itemKey(items[i]))) update(rows[i], items[i]);
                else rows.Insert(i, create(items[i]));
            }
            return;
        }
        Move(rows, items, rowKey, itemKey, create, update);
    }

    /// <summary>A short list whose rows changed their order: each row is moved to its place.</summary>
    static void Move<TRow, TItem, TKey>(ObservableCollection<TRow> rows, IReadOnlyList<TItem> items, Func<TRow, TKey> rowKey, Func<TItem, TKey> itemKey,
        Func<TItem, TRow> create, Action<TRow, TItem> update) where TKey : notnull
    {
        var comparer = EqualityComparer<TKey>.Default;
        for (var i = 0; i < items.Count; i++)
        {
            var key = itemKey(items[i]);
            var at = -1;
            for (var j = i; j < rows.Count; j++)
                if (comparer.Equals(rowKey(rows[j]), key)) { at = j; break; }
            if (at < 0)
            {
                rows.Insert(i, create(items[i]));
                continue;
            }
            if (at != i) rows.Move(at, i);
            update(rows[i], items[i]);
        }
    }
}

/// <summary>Plays one phrase at a time, from its start to its end, from pieces of the project's audio
/// copy that the Host decodes exactly (D87 point 12: no audio file is written). A second click on the
/// same phrase stops it.</summary>
public sealed class PhrasePlayer
{
    readonly PcmPlayer _player = new();
    readonly Func<Guid, long, long, CancellationToken, Task<byte[]>> _fetch;

    /// <param name="fetch">The samples of (file, start, length) in milliseconds.</param>
    public PhrasePlayer(Func<Guid, long, long, CancellationToken, Task<byte[]>> fetch)
    {
        _fetch = fetch;
        _player.Ended += Stop;
        _player.Failed += _ =>
        {
            var id = PlayingId;
            Stop();
            if (id is not null) Failed?.Invoke(id);
        };
    }

    /// <summary>The phrase playing now, or null.</summary>
    public string? PlayingId { get; private set; }

    public event Action? Changed;
    public event Action<string>? Failed;

    public void Toggle(PhraseDto phrase)
    {
        if (PlayingId == phrase.Id)
        {
            Stop();
            return;
        }
        Stop();
        if (phrase.AudioPath is null)
        {
            Failed?.Invoke(phrase.Id);
            return;
        }
        PlayingId = phrase.Id;
        var item = phrase.ItemId;
        // A little before and after the phrase, faded in and out (D94).
        _player.Play((start, length, stop) => _fetch(item, start, length, stop), phrase.PlayStartMs ?? phrase.StartMs, phrase.PlayEndMs ?? phrase.EndMs, fade: true);
        Changed?.Invoke();
    }

    public void Stop()
    {
        _player.Stop();
        if (PlayingId is null) return;
        PlayingId = null;
        Changed?.Invoke();
    }

    /// <summary>Stops; nothing of the project is held open.</summary>
    public void Close() => Stop();
}

public enum VoiceEntryKind { Character, Pool, Question, NewVoice }

/// <summary>What is selected in the Voices tab's left panel.</summary>
public readonly record struct VoiceSelection(VoiceEntryKind Kind, Guid Id);

/// <summary>One entry of the left panel (51 A): a character, «Muestras por asignar» or a single-voice
/// question (52 A); D90 removed the entry per file with speech nobody recognizes. Its texts are read
/// from the tab's current data, so a refresh only raises them again.</summary>
public sealed class VoiceEntry(VoicesViewModel owner, VoiceEntryKind kind, Guid id) : ObservableObject
{
    public VoiceEntryKind Kind => kind;
    public Guid Id => id;
    ProjectVoicesDto? Data => owner.Data;
    VoiceDto? Voice => Data?.Voices.FirstOrDefault(v => v.Id == id);
    SingleVoiceQuestionDto? Question => Data?.Questions.FirstOrDefault(q => q.ItemId == id);
    NewVoiceDto? NewVoice => Data?.NewVoices?.FirstOrDefault(n => n.Id == id);
    int Total => Data?.Enough?.References ?? 10;

    public bool IsCharacter => kind == VoiceEntryKind.Character;
    /// <summary>D314 (264 C): the bar of steps; a character with only a whole source of theirs has nothing to count.</summary>
    public bool HasSteps => Voice is { State: not VoiceState.AnsweredOnly };
    public IReadOnlyList<Brush> StepBrushes => HasSteps ? VoiceText.StepBrushes(Voice, Total) : [];
    /// <summary>The one more answers help most, told once the character shown needs no more.</summary>
    bool IsNext => IsCharacter && Data?.Enough?.Next == id && owner.SelectedHasEnough;
    public string Initials => Voice is { } voice ? Display.Initials(voice.Name) : "";

    public Geometry Icon => kind switch { VoiceEntryKind.Question => Icons.Mic, VoiceEntryKind.NewVoice => Icons.VoiceQuestion, _ => Icons.Wave };

    public Brush IconBrush => VoiceText.BrushOf(kind == VoiceEntryKind.NewVoice ? "Clipper.Warning" : "Clipper.Accent");

    public string Title => kind switch
    {
        VoiceEntryKind.Character => Voice?.Name ?? "",
        VoiceEntryKind.Question => Question?.ItemName ?? "",
        VoiceEntryKind.NewVoice => Loc.Text("Voices.NewVoice.EntryTitle"),
        _ => Loc.Text("Voices.Pool.Title"),
    };

    public string Line
    {
        get
        {
            switch (kind)
            {
                case VoiceEntryKind.Character when Voice is { } voice:
                    if (voice.References == 0) return Loc.Text("Voices.Entry.None");
                    var count = voice.References < Total && !VoiceText.HasEnough(voice)
                        ? Loc.Format("Voices.Character.Progress", ("count", voice.References), ("min", Total))
                        : Loc.Plural("Voices.Entry.References", voice.References);
                    return voice.Strictness.Automatic ? count
                        : Loc.Format("Voices.Join", ("first", count), ("second", Loc.Format("Voices.Entry.Step", ("step", VoiceText.StepLower(voice.Strictness)))));
                case VoiceEntryKind.Question when Question is { } question:
                    return Loc.Format("Voices.Question.Line", ("kind", owner.KindText(question)));
                case VoiceEntryKind.NewVoice when NewVoice is { } voice:
                    return Loc.Format("Voices.NewVoice.Line", ("answers", Loc.Plural("Voices.NewVoice.Answers", voice.PhraseIds.Count)),
                        ("files", Loc.Plural("Voices.NewVoice.Files", voice.Items)));
                case VoiceEntryKind.Pool when Data is { } data:
                    var files = Loc.Plural("Voices.Pool.Files", data.ItemsPrepared);
                    return data.Pool.Count == 0 ? files
                        : Loc.Format("Voices.Pool.Entry", ("assigned", data.PoolAssigned), ("total", data.Pool.Count), ("files", files));
                default:
                    return "";
            }
        }
    }

    public string State => kind switch
    {
        VoiceEntryKind.Character => Voice?.State switch
        {
            not VoiceState.AnsweredOnly when VoiceText.HasEnough(Voice) => Loc.Text("Voices.State.Enough"),
            not null when IsNext => Loc.Text("Voices.State.Next"),
            VoiceState.Recognized => Loc.Text("Voices.State.RecognizedLearning"),
            VoiceState.NeedsMore => Loc.Text("Voices.State.NeedsMore"),
            VoiceState.AnsweredOnly => Loc.Text("Voices.State.AnsweredOnly"),
            VoiceState.NoReferences => Loc.Text(Voice.SearchesName ? "Voices.Named.State" : "Voices.State.NoReferences"),
            _ => "",
        },
        VoiceEntryKind.Question => Loc.Text("Voices.Question.State"),
        VoiceEntryKind.NewVoice => Loc.Text("Voices.NewVoice.State"),
        _ => "",
    };

    public Brush StateBrush => VoiceText.BrushOf(kind switch
    {
        VoiceEntryKind.Character => Voice?.State switch
        {
            not null when IsNext => "Clipper.Accent",
            VoiceState.Recognized or VoiceState.AnsweredOnly => "Clipper.Active",
            VoiceState.NeedsMore => "Clipper.Warning",
            VoiceState.NoReferences when Voice.SearchesName => "Clipper.Accent",
            _ => "Clipper.Muted",
        },
        _ => "Clipper.Warning",
    });

    public bool IsSelected
    {
        get => owner.IsSelected(this);
        set { if (value) owner.Select(this); }
    }

    public void Refresh() => Raise(string.Empty);
}

/// <summary>A phrase with its play button, its text in quotes and where it is: «S01E03 · 12:41 · 2,8 s».</summary>
public class PhraseRow : ObservableObject
{
    string? _error;

    public PhraseRow(VoicesViewModel owner, PhraseDto dto)
    {
        Owner = owner;
        Dto = dto;
        PlayCommand = new RelayCommand(() => { Error = null; Play(); });
    }

    protected VoicesViewModel Owner { get; }
    public PhraseDto Dto { get; private set; }
    public string Id => Dto.Id;
    public string Quote => Loc.Format("Voices.Quote", ("text", Dto.Text.Trim()));
    /// <summary>D307: where this phrase says the name of the character whose card is shown; null when it does not.</summary>
    protected virtual (int Start, int Length)? NameAt => null;
    public bool SaysName => QuoteParts is not null;
    public string QuoteBefore => QuoteParts?.Before ?? "";
    public string QuoteName => QuoteParts?.Name ?? "";
    public string QuoteAfter => QuoteParts?.After ?? "";
    (string Before, string Name, string After)? QuoteParts
    {
        get
        {
            if (NameAt is not { } at || at.Start < 0 || at.Length <= 0 || at.Start + at.Length > Dto.Text.Length) return null;
            var (text, quote) = (Dto.Text.Trim(), Quote);
            var start = quote.IndexOf(text, StringComparison.Ordinal) + at.Start - (Dto.Text.Length - Dto.Text.TrimStart().Length);
            return start < 0 || start + at.Length > quote.Length ? null : (quote[..start], quote.Substring(start, at.Length), quote[(start + at.Length)..]);
        }
    }
    public virtual string Meta => Loc.Format("Voices.Meta", ("item", Dto.ItemName), ("time", SourceText.Clock(Dto.StartMs)), ("length", VoiceText.Seconds(Dto.EndMs - Dto.StartMs)));
    public bool IsPlaying => Owner.Player.PlayingId == Dto.Id;
    public Geometry PlayIcon => IsPlaying ? Icons.Stop : Icons.Play;
    public string PlayTooltip => IsPlaying ? Loc.Text("Voices.Stop") : PlayTooltipText;
    public virtual string PlayTooltipText => Loc.Text("Voices.Play");
    public ICommand PlayCommand { get; }

    /// <summary>▶: the phrase's audio (in a card's moment, the video from that phrase instead).</summary>
    protected virtual void Play() => Owner.TogglePhrase(Dto);

    /// <summary>A failed action on this phrase, shown under it (S0: the error at the action).</summary>
    public string? Error
    {
        get => _error;
        set { Set(ref _error, value); Raise(nameof(HasError)); }
    }

    public bool HasError => Error is not null;

    public virtual void Update(PhraseDto dto)
    {
        Dto = dto;
        Raise(string.Empty);
    }

    public virtual void Relocalize() => Raise(string.Empty);

    public void RefreshPlaying()
    {
        Raise(nameof(IsPlaying));
        Raise(nameof(PlayIcon));
        Raise(nameof(PlayTooltip));
    }
}

public enum SpeakerChipKind { Character, Add, NotListed, Mixed }

/// <summary>One answer to «¿Quién habla?»: a character, «+ Otro personaje», «No es de la lista» or
/// «Varias voces o no se entiende». The assigned one is highlighted; a click on it clears the answer.</summary>
public sealed class SpeakerChip(SampleRow row, SpeakerChipKind kind, Guid? voiceId, string? name) : ObservableObject
{
    public SampleRow Row => row;
    public SpeakerChipKind Kind => kind;
    public Guid? VoiceId => voiceId;
    public string? Name => name;

    public string Text => kind switch
    {
        SpeakerChipKind.Add => Loc.Text("Voices.Chip.Other"),
        SpeakerChipKind.NotListed => Loc.Text("Voices.Chip.NotListed"),
        SpeakerChipKind.Mixed => Loc.Text("Voices.Chip.Mixed"),
        _ => name ?? "",
    };

    public bool IsAdd => kind == SpeakerChipKind.Add;
    public bool IsNegative => kind is SpeakerChipKind.NotListed or SpeakerChipKind.Mixed;
    public bool GapBefore => kind == SpeakerChipKind.NotListed;
    public bool IsAssigned => row.IsAssigned(this);
    public bool IsNaming => IsAdd && row.IsNaming;
    public bool ShowButton => !IsNaming;
    public string? Tooltip => IsAssigned ? Loc.Text("Voices.Chip.Clear") : null;

    public void Refresh() => Raise(string.Empty);
}

/// <summary>A sample of «Muestras por asignar» (51 A) with its «¿Quién habla?» chips. «+ Otro personaje»
/// opens a name field in its place that creates the character with this sample.</summary>
public class SampleRow : PhraseRow
{
    IReadOnlyList<VoiceDto> _voices;
    (PhraseLabelKind? Kind, Guid? VoiceId)? _local;
    bool _naming;
    string _newName = "";
    string? _nameError;

    public SampleRow(VoicesViewModel owner, PhraseDto dto, IReadOnlyList<VoiceDto> voices) : base(owner, dto)
    {
        _voices = voices;
        ChipCommand = new RelayCommand(async p => { if (p is SpeakerChip chip) await ChooseAsync(chip); });
        ConfirmNameCommand = new RelayCommand(async () => await ConfirmNameAsync());
        CancelNameCommand = new RelayCommand(() => IsNaming = false);
        BuildChips();
    }

    public ObservableCollection<SpeakerChip> Chips { get; } = [];
    public ICommand ChipCommand { get; }
    public ICommand ConfirmNameCommand { get; }
    public ICommand CancelNameCommand { get; }

    PhraseLabelKind? Label => _local is { } local ? local.Kind : Dto.Label;
    Guid? LabelVoice => _local is { } local ? local.VoiceId : Dto.VoiceId;

    public bool IsAssigned(SpeakerChip chip) => chip.Kind switch
    {
        SpeakerChipKind.Character => Label is PhraseLabelKind.Voice or PhraseLabelKind.Noisy && LabelVoice == chip.VoiceId,
        SpeakerChipKind.NotListed => Label == PhraseLabelKind.Other,
        SpeakerChipKind.Mixed => Label == PhraseLabelKind.Mixed,
        _ => false,
    };

    public bool IsNaming
    {
        get => _naming;
        set
        {
            if (!Set(ref _naming, value)) return;
            if (!value)
            {
                _newName = "";
                NameError = null;
                Raise(nameof(NewName));
            }
            foreach (var chip in Chips) chip.Refresh();
        }
    }

    public string NewName
    {
        get => _newName;
        set { if (Set(ref _newName, value)) NameError = null; }
    }

    public string? NameError
    {
        get => _nameError;
        private set { Set(ref _nameError, value); Raise(nameof(HasNameError)); }
    }

    public bool HasNameError => NameError is not null;

    void BuildChips()
    {
        Chips.Clear();
        foreach (var voice in _voices) Chips.Add(new SpeakerChip(this, SpeakerChipKind.Character, voice.Id, voice.Name));
        Chips.Add(new SpeakerChip(this, SpeakerChipKind.Add, null, null));
        Chips.Add(new SpeakerChip(this, SpeakerChipKind.NotListed, null, null));
        Chips.Add(new SpeakerChip(this, SpeakerChipKind.Mixed, null, null));
    }

    /// <summary>The answers of this row still on their way, and the load of the phrases that was the last one started when the Host had
    /// saved the latest of them. What was shown at once stays until a load started after that brings the Host's answer, so a load
    /// that was already on its way (or a refresh of the characters) never takes it back (n2.14: I had to click several
    /// times).</summary>
    int _pending;
    long _savedAt = -1;

    /// <summary>The number of the last load of the phrases started; a row outside a deck has none.</summary>
    protected virtual long LoadsStarted => 0;

    /// <summary>The deck passes to its next card: these answers are of the one that leaves.</summary>
    protected virtual bool IsLocked => false;

    /// <param name="load">The load of the phrases this data comes from; <see cref="long.MaxValue"/> outside a deck, -1 for the same
    /// data with new characters.</param>
    public void Update(PhraseDto dto, IReadOnlyList<VoiceDto> voices, long load = long.MaxValue)
    {
        var sameVoices = voices.Count == _voices.Count && voices.Zip(_voices).All(p => p.First.Id == p.Second.Id && p.First.Name == p.Second.Name);
        _voices = voices;
        if (_pending == 0 && load > _savedAt) _local = null;
        base.Update(dto);
        if (!sameVoices) BuildChips();
        else foreach (var chip in Chips) chip.Refresh();
    }

    public override void Relocalize()
    {
        base.Relocalize();
        foreach (var chip in Chips) chip.Refresh();
    }

    async Task ChooseAsync(SpeakerChip chip)
    {
        if (IsLocked) return;
        if (chip.IsAdd)
        {
            NewName = "";
            IsNaming = true;
            return;
        }
        Error = null;
        var clear = chip.IsAssigned;
        PhraseLabelKind? kind = clear ? null : chip.Kind switch
        {
            SpeakerChipKind.NotListed => PhraseLabelKind.Other,
            SpeakerChipKind.Mixed => PhraseLabelKind.Mixed,
            _ => PhraseLabelKind.Voice,
        };
        var voice = kind == PhraseLabelKind.Voice ? chip.VoiceId : null;
        // The answer shows at once; the refresh that follows confirms it.
        _local = (kind, voice);
        foreach (var each in Chips) each.Refresh();
        _pending++;
        var failure = await Owner.LabelAsync(Id, kind, voice, null, () => _savedAt = LoadsStarted);
        _pending--;
        if (failure is null) return;
        _local = null;
        foreach (var each in Chips) each.Refresh();
        Error = VoiceText.Error(failure);
    }

    async Task ConfirmNameAsync()
    {
        if (IsLocked) return;
        var name = NewName.Trim();
        if (name.Length == 0)
        {
            IsNaming = false;
            return;
        }
        _pending++;
        var failure = await Owner.LabelAsync(Id, PhraseLabelKind.Voice, null, name, () => _savedAt = LoadsStarted);
        _pending--;
        if (failure is null) IsNaming = false;
        else NameError = VoiceText.NameError(failure);
    }
}

/// <summary>A character's reference (51, shared): confirmed by the user, with «Quitar».</summary>
public sealed class ReferenceRow : PhraseRow
{
    public ReferenceRow(VoicesViewModel owner, PhraseDto dto) : base(owner, dto) =>
        RemoveCommand = new RelayCommand(async () =>
        {
            Error = null;
            if (await Owner.LabelAsync(Id, null, null, null) is { } failure) Error = VoiceText.Error(failure);
        });

    public override string Meta => Loc.Format("Voices.Confirmed", ("meta", base.Meta));
    public ICommand RemoveCommand { get; }
}

/// <summary>A file attributed whole to the character with «Sí, todo es de X» (D85), with «Cambiar la respuesta».</summary>
public sealed class AnsweredRow : ObservableObject
{
    string? _error;

    public AnsweredRow(VoicesViewModel owner, AnsweredItemDto dto)
    {
        Dto = dto;
        ChangeCommand = new RelayCommand(async () =>
        {
            Error = null;
            if (await owner.UndoAnswerAsync(Dto.ItemId) is { } failure) Error = VoiceText.Error(failure);
        });
    }

    public AnsweredItemDto Dto { get; private set; }
    public Guid ItemId => Dto.ItemId;
    public string Title => Loc.Format("Voices.Answered.Title", ("name", Dto.ItemName));
    public ICommand ChangeCommand { get; }

    public string? Error
    {
        get => _error;
        private set { Set(ref _error, value); Raise(nameof(HasError)); }
    }

    public bool HasError => Error is not null;

    public void Update(AnsweredItemDto dto)
    {
        Dto = dto;
        Raise(string.Empty);
    }
}

/// <summary>Panels on the right of the Voices tab that list phrases, so playback can mark the one playing.</summary>
public interface IPhrasePanel
{
    IEnumerable<PhraseRow> PhraseRows { get; }
}

/// <summary>«Muestras por asignar» (51 A). The empty states follow the 51 sheet: preparing, no sources
/// yet and nothing left to assign.</summary>
public sealed class PoolPanel : ObservableObject, IPhrasePanel
{
    readonly VoicesViewModel _owner;
    string? _error;

    public PoolPanel(VoicesViewModel owner) : base(followLanguage: true)
    {
        _owner = owner;
        ShowSourcesCommand = owner.ShowSourcesCommand;
        // D224: one sample at a time; the samples nobody answered are its cards, ten more when they run out.
        Deck = new DeckPanel(owner, DeckKind.Pool, () => _owner.Data?.Pool.Where(p => p.Label is null).ToList() ?? [], () => null,
            owner.RefreshAsync, owner.MorePoolAsync, () => _owner.Data is { PoolMore: > 0 });
        Update();
    }

    ProjectVoicesDto? Source => _owner.Data;
    public DeckPanel Deck { get; }
    public IEnumerable<PhraseRow> PhraseRows => Deck.Rows.OfType<PhraseRow>();
    public ICommand ShowSourcesCommand { get; }

    public string Title => Loc.Text("Voices.Pool.Title");
    public string Subtitle => Loc.Text("Voices.Pool.Subtitle");
    public bool HasRows => Source is { Pool.Count: > 0 };
    public string AssignedText => Loc.Format("Voices.Pool.Assigned", ("assigned", Source?.PoolAssigned ?? 0), ("total", Source?.Pool.Count ?? 0));

    // ------------------------------------------------------------------ empty states (51 sheet)

    ProjectVoicesDto? Data => _owner.Data;
    public bool ShowNoSources => Data is { ItemsTotal: 0 } && !HasRows;
    public bool ShowPreparing => !HasRows && Data is { ItemsTotal: > 0, ModelsReady: true } data && data.ItemsPrepared < data.ItemsTotal;
    public bool ShowWaiting => !HasRows && Data is { ItemsTotal: > 0, ModelsReady: false } data && data.ItemsPrepared < data.ItemsTotal;
    public bool ShowDone => !HasRows && Source is not null && !ShowNoSources && !ShowPreparing && !ShowWaiting;
    public bool ShowState => ShowNoSources || ShowPreparing || ShowWaiting || ShowDone;
    public string StateTitle => Loc.Text(ShowNoSources ? "Voices.Empty.Title" : ShowPreparing ? "Voices.Preparing.Title" : ShowWaiting ? "Voices.Waiting.Title" : "Voices.Done.Title");
    public string StateText => ShowNoSources ? Loc.Text("Voices.Empty.Text")
        : ShowPreparing ? Loc.Format("Voices.Preparing.Text", ("prepared", Data!.ItemsPrepared), ("total", Data.ItemsTotal))
        : ShowWaiting ? Loc.Text("Voices.Waiting.Text")
        : Loc.Text("Voices.Done.Text");
    public double PreparedPercent => Data is { ItemsTotal: > 0 } data ? 100.0 * data.ItemsPrepared / data.ItemsTotal : 0;

    public string? Error
    {
        get => _error;
        private set { Set(ref _error, value); Raise(nameof(HasError)); }
    }

    public bool HasError => Error is not null;

    /// <summary>The data changed: the deck keeps its card and follows the rest.</summary>
    public void Update()
    {
        Deck.OnData();
        Raise(string.Empty);
    }
}

/// <summary>One step of a character's strictness scale (D88), as in Settings.</summary>
public sealed class VoiceStepItem(CharacterPanel owner, VoiceStrictness.Step step) : ObservableObject
{
    public VoiceStrictness.Step Step => step;
    public string Label => VoiceText.StepLabel(step.Key);

    public bool IsChecked
    {
        get => owner.IsStep(step);
        set { if (value) owner.ApplyStep(step); }
    }

    public void Refresh() => Raise(string.Empty);
}

/// <summary>A character (51, shared): its references with «Quitar», suggestions that look like it with
/// «Es X» and «No», whole sources answered for it, and its strictness on the
/// five-step scale with «Personalizar» and the count of what it recognizes in the whole project.</summary>
public sealed class CharacterPanel : ObservableObject, IPhrasePanel
{
    readonly VoicesViewModel _owner;
    readonly DispatcherTimer _save;
    VoiceDetailDto? _detail;
    bool _customize;
    double _similarity;
    double _margin;
    bool _saving;
    bool _loaded;
    string? _error;

    public CharacterPanel(VoicesViewModel owner, Guid voiceId) : base(followLanguage: true)
    {
        _owner = owner;
        VoiceId = voiceId;
        _save = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _save.Tick += async (_, _) => { _save.Stop(); await SaveStrictnessAsync(_similarity / 100, _margin / 100); };
        foreach (var step in VoiceStrictness.Steps) Steps.Add(new VoiceStepItem(this, step));
        RenameCommand = new RelayCommand(async () => { if (Voice is { } voice) await owner.RenameAsync(voice); });
        RemoveCommand = new RelayCommand(async () => { if (Voice is { } voice) await owner.RemoveAsync(voice); });
        CustomizeCommand = new RelayCommand(() => Customize = !Customize);
        FixCommand = new RelayCommand(() => ManualOpen = true);
        AutomaticCommand = new RelayCommand(async () =>
        {
            // A slider moved a moment ago must not fix the values again after this (review 8).
            _save.Stop();
            ManualOpen = false;
            Customize = false;
            await SaveStrictnessAsync(null, null);
        });
        // D224: the suggestions one at a time, read again with the tab for «Confirmar y siguiente».
        Deck = new DeckPanel(owner, DeckKind.Suggestions, () => _detail?.Suggestions ?? [], () => Voice, async () => { await owner.RefreshAsync(); await LoadAsync(); });
        ToggleReferencesCommand = new RelayCommand(() => ReferencesOpen = !ReferencesOpen);
        Named = new NameSearchPanel(this, new RelayCommand(owner.ShowPool), async (on, names) =>
        {
            await owner.Shell.Client.SetVoiceNamedAsync(owner.ProjectId, VoiceId, new VoiceNamedRequest(on, names));
            await LoadAsync();
            Deck.Renew();
            owner.RefreshSoon();
        });
        StopCommand = new RelayCommand(Go);
        ReadStrictness();
    }

    public Guid VoiceId { get; }
    VoiceDto? Voice => _owner.Data?.Voices.FirstOrDefault(v => v.Id == VoiceId) ?? _detail?.Voice;
    int Min => _owner.Data?.MinReferences ?? 3;

    public ObservableCollection<ReferenceRow> References { get; } = [];
    public DeckPanel Deck { get; }
    public ObservableCollection<AnsweredRow> Answered { get; } = [];
    public ObservableCollection<VoiceStepItem> Steps { get; } = [];
    public IEnumerable<PhraseRow> PhraseRows => References.Cast<PhraseRow>().Concat(Deck.Rows.OfType<PhraseRow>());
    public ICommand ToggleReferencesCommand { get; }
    public ICommand RenameCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand CustomizeCommand { get; }
    public ICommand FixCommand { get; }
    public ICommand AutomaticCommand { get; }
    public ICommand StopCommand { get; }

    public string Name => Voice?.Name ?? "";
    public double MinSimilarity => Voice?.Strictness.MinSimilarity ?? ProcessingLimits.DefaultMinSimilarity;
    public bool IsRecognized => Voice?.State == VoiceState.Recognized;
    /// <summary>D307: «Buscar donde dicen su nombre».</summary>
    public NameSearchPanel Named { get; }

    public string PillText => Voice is not { } voice ? ""
        : IsRecognized ? Loc.Plural("Voices.Character.Recognized", voice.References)
        : Loc.Format("Voices.Character.Progress", ("count", voice.References), ("min", Min));
    public PillKind PillKind => IsRecognized ? PillKind.Ok : Voice?.State == VoiceState.AnsweredOnly ? PillKind.Neutral : PillKind.Warn;

    public string Subtitle => Voice is not { } voice ? "" : voice.State switch
    {
        VoiceState.Recognized => Loc.Text("Voices.Character.Text.Recognized"),
        VoiceState.NeedsMore => Loc.Plural("Voices.Character.Text.NeedsMore", Min - voice.References),
        VoiceState.AnsweredOnly => Loc.Format("Voices.Character.Text.Answered", ("min", Min)),
        _ => Loc.Format(voice.SearchesName ? "Voices.Character.Text.NoneNamed" : "Voices.Character.Text.None", ("min", Min)),
    };

    public bool IsEmpty => _loaded && References.Count == 0 && (_detail?.Suggestions.Count ?? 0) == 0 && Answered.Count == 0;

    /// <summary>The references fold to one line until opened (D94), so answering moves nothing.</summary>
    public bool ReferencesOpen
    {
        get => _referencesOpen;
        set { _referencesOpen = value; Raise(); Raise(nameof(ReferencesToggleText)); }
    }
    bool _referencesOpen;
    public bool HasReferences => References.Count > 0;
    public string ReferencesLine => Loc.Plural("Voices.References.Line", References.Count);
    public string ReferencesToggleText => Loc.Text(ReferencesOpen ? "Voices.References.Hide" : "Voices.References.Show");

    // ------------------------------------------------------------------ the meter and the strictness (D91; D15, D88)

    public string MeterTitle => Loc.Format("Voices.Meter.Title", ("name", Name));
    /// <summary>D314: how far its answers are from enough. Answering never takes it down.</summary>
    public bool HasProgress => IsRecognized && Voice?.Progress is not null;
    public double ProgressPercent => Math.Round((Voice?.Progress ?? 0) * 100);
    public string ProgressText => Loc.Format("Voices.Meter.Percent", ("percent", ProgressPercent));
    public GridLength ProgressStar => new(Math.Max(ProgressPercent, 0.001), GridUnitType.Star);
    public GridLength ProgressRestStar => new(Math.Max(100 - ProgressPercent, 0.001), GridUnitType.Star);
    /// <summary>The label's column never narrower than its text near 0 % (review).</summary>
    public GridLength LabelStar => new(Math.Max(ProgressPercent, 7), GridUnitType.Star);
    public GridLength LabelRestStar => new(Math.Max(100 - Math.Max(ProgressPercent, 7), 0.001), GridUnitType.Star);
    public string MeterText
    {
        get
        {
            if (!IsRecognized)
                return Voice is { State: VoiceState.AnsweredOnly } ? "" : Loc.Plural("Voices.Meter.Missing", Math.Max(1, Min - (Voice?.References ?? 0)));
            return Loc.Text(Automatic ? "Voices.Meter.Text" : "Voices.Meter.TextManual");
        }
    }
    public bool ShowMeter => Voice is not null && Voice.State != VoiceState.AnsweredOnly;

    /// <summary>The values in use: automatic from the answers, or fixed by hand.</summary>
    public string ValuesText => Loc.Format(Automatic ? "Voices.Meter.Auto" : "Voices.Meter.Manual",
        ("similarity", Math.Round(_similarity)), ("margin", Math.Round(_margin)));
    public bool Automatic => Voice?.Strictness.Automatic ?? true;
    /// <summary>«Fijarla a mano» shows the five steps; a step or «Personalizar» fixes the values.</summary>
    public bool ManualOpen
    {
        get => _manualOpen || !Automatic;
        set
        {
            _manualOpen = value;
            Raise();
            Raise(nameof(ShowFix));
            Raise(nameof(ShowAutomatic));
            foreach (var step in Steps) step.Refresh();
        }
    }
    bool _manualOpen;
    public bool ShowFix => Automatic && !ManualOpen;
    public bool ShowAutomatic => !Automatic || _manualOpen;
    public string SimilarityText => Loc.Format("Settings.Voices.Percent", ("n", Math.Round(_similarity)));
    public string MarginText => Loc.Format("Settings.Voices.Percent", ("n", Math.Round(_margin)));

    public bool Customize
    {
        get => _customize;
        set => Set(ref _customize, value);
    }

    /// <summary>Minimum similarity as a whole percentage, within D88's range.</summary>
    public double SimilarityPercent
    {
        get => Math.Round(_similarity);
        set => Change(Math.Clamp(Math.Round(value), StrictnessRange.SimilarityLow, StrictnessRange.SimilarityHigh), _margin);
    }

    /// <summary>The lead over the next character as a whole percentage.</summary>
    public double MarginPercent
    {
        get => Math.Round(_margin);
        set => Change(_similarity, Math.Clamp(Math.Round(value), StrictnessRange.MarginLow, StrictnessRange.MarginHigh));
    }

    /// <summary>While automatic no step is chosen, so any step, the current values' too, fixes them (review 5).</summary>
    public bool IsStep(VoiceStrictness.Step step) => !Automatic && VoiceStrictness.Match(_similarity / 100, _margin / 100) == step;

    public void ApplyStep(VoiceStrictness.Step step)
    {
        if (IsStep(step)) return;
        _similarity = Math.Round(step.MinSimilarity * 100);
        _margin = Math.Round(step.Margin * 100);
        RaiseStrictness();
        _save.Stop();
        _ = SaveStrictnessAsync(step.MinSimilarity, step.Margin);
    }

    void Change(double similarity, double margin)
    {
        if (similarity == Math.Round(_similarity) && margin == Math.Round(_margin)) return;
        _similarity = similarity;
        _margin = margin;
        RaiseStrictness();
        _save.Stop();
        _save.Start();
    }

    void ReadStrictness()
    {
        // A value being moved keeps what the user set until it is saved.
        if (_save.IsEnabled || _saving || Voice is not { } voice) return;
        _similarity = Math.Round(voice.Strictness.MinSimilarity * 100);
        _margin = Math.Round(voice.Strictness.Margin * 100);
    }

    void RaiseStrictness()
    {
        foreach (var name in new[] { nameof(ValuesText), nameof(SimilarityPercent), nameof(MarginPercent), nameof(SimilarityText), nameof(MarginText),
                     nameof(Automatic), nameof(ManualOpen), nameof(ShowFix), nameof(ShowAutomatic) })
            Raise(name);
        foreach (var step in Steps) step.Refresh();
    }

    async Task SaveStrictnessAsync(double? similarity, double? margin)
    {
        _saving = true;
        Error = null;
        try
        {
            await _owner.Shell.Client.SetVoiceStrictnessAsync(_owner.ProjectId, VoiceId,
                new VoiceStrictnessRequest(similarity is { } s ? Math.Round(s, 2) : null, margin is { } m ? Math.Round(m, 2) : null));
        }
        catch (HostApiException ex)
        {
            Error = VoiceText.Error(ex);
        }
        finally
        {
            _saving = false;
        }
        await _owner.RefreshAsync();
    }

    // ------------------------------------------------------------------ when to stop (D314: 264 A, 265)

    VoicesEnoughDto? Together => _owner.Data?.Enough;
    int Characters => _owner.Data?.Voices.Count ?? 0;
    /// <summary>One with only a whole source of theirs is asked for nothing, so it keeps the count alone.</summary>
    public bool HasStop => Together is not null && Voice is { State: not VoiceState.AnsweredOnly };
    public bool HasEnough => HasStop && VoiceText.HasEnough(Voice);
    bool AllReady => HasEnough && Characters > 1 && Together?.Next is null;
    VoiceDto? Next => _owner.Data?.Voices.FirstOrDefault(v => v.Id == Together?.Next);
    /// <summary>Another character's phrases help now, and it has none of its own to show: they are among the samples.</summary>
    bool FromSamples => Characters == 1 || Next is { References: 0, SearchesName: false };

    public string StopTitle => Voice is not { } voice || !HasStop ? ""
        : AllReady ? Loc.Text("Voices.Enough.All")
        : HasEnough ? Loc.Format("Voices.Enough.Done", ("name", Name))
        : voice.Enough switch
        {
            VoiceEnough.Missing => Loc.Plural("Voices.Enough.Missing", Math.Max(1, Min - voice.References), ("name", Name)),
            VoiceEnough.More => Loc.Format("Voices.Enough.More", ("count", voice.References), ("total", Together!.References)),
            _ => Loc.Text("Voices.Enough.Almost"),
        };

    public string StopText => Voice is not { } voice || !HasStop ? ""
        : AllReady ? Loc.Plural("Voices.Enough.AllText", Characters)
        : HasEnough && Characters == 1 ? Loc.Format("Voices.Enough.AloneText", ("count", Together!.Apart))
        : voice.Enough switch
        {
            VoiceEnough.Missing => Loc.Format("Voices.Enough.MissingText", ("min", Min)),
            // Once enough, always so: my last answers may be changing it more again.
            VoiceEnough.Settled when voice.Learning >= Together!.Settled => Loc.Text("Voices.Enough.SettledText"),
            VoiceEnough.Settled or VoiceEnough.Many => Loc.Format("Voices.Enough.ManyText", ("count", voice.References)),
            VoiceEnough.NothingLeft => Loc.Text("Voices.Enough.NothingText"),
            VoiceEnough.Almost when voice.Learning is { } learning => Loc.Format("Voices.Enough.AlmostText",
                ("changed", Math.Round((1 - learning) * 100)), ("limit", Math.Round((1 - Together!.Settled) * 100)), ("many", Together.Many)),
            _ => Loc.Text("Voices.Enough.MoreText"),
        };

    public Brush StopBrush => VoiceText.BrushOf(HasEnough ? "Clipper.Active" : Voice?.Enough == VoiceEnough.Missing ? "Clipper.Warning" : "Clipper.Text");
    public bool HasStopSteps => HasStop && !HasEnough;
    public IReadOnlyList<Brush> StepBrushes => HasStopSteps ? VoiceText.StepBrushes(Voice, Together!.References) : [];

    public string StopAction => AllReady ? Loc.Text("Clips.Empty.Show")
        : FromSamples ? Loc.Text("Voices.Named.ShowSamples")
        : Loc.Format("Voices.Enough.Next", ("name", Next?.Name ?? ""));

    void Go()
    {
        if (AllReady) _owner.ShowExtraction();
        else if (FromSamples) _owner.ShowPool();
        else if (Next is { } next) _owner.ShowCharacter(next.Id);
    }

    // ------------------------------------------------------------------ the count (D87 point 8)

    /// <summary>What it recognizes; with every character ready, what all of them do (D314).</summary>
    VoiceCountDto? Count => CountsAll ? Together!.Total : _detail?.Count;
    bool CountsAll => AllReady && Together?.Total is not null;
    /// <summary>Whose the figures are: with every character ready they are everyone's, and were taken for this one's.</summary>
    public string CountOf => CountsAll ? Loc.Text("Clips.Filter.AllCharacters") : Name;
    /// <summary>D314: nothing to count until the voice is recognized.</summary>
    public bool HasCount => Count is not null && (IsRecognized || !HasStop);
    public bool HasBox => HasStop || HasCount;
    public string CountPhrases => Loc.Plural("Voices.Count.Phrases", Count?.Phrases ?? 0);
    public string CountMeta => Loc.Format("Voices.Join", ("first", VoiceText.Duration(Count?.SpeechMs ?? 0)), ("second", Loc.Plural("Voices.Count.Files", Count?.Items ?? 0)));
    public bool HasDoubtful => Count is { Doubtful: > 0 };
    public string CountDoubtful => Loc.Plural("Voices.Count.Doubtful", Count?.Doubtful ?? 0);

    public string? Error
    {
        get => _error;
        private set { Set(ref _error, value); Raise(nameof(HasError)); }
    }

    public bool HasError => Error is not null;

    /// <summary>The tab's data changed: the character's name, state and strictness follow.</summary>
    public void UpdateVoice()
    {
        ReadStrictness();
        SyncAnswered();
        Raise(string.Empty);
        foreach (var step in Steps) step.Refresh();
        Deck.OnData();
    }

    void SyncAnswered() =>
        ListSync.Sync(Answered, _owner.Data?.Answered.Where(a => a.VoiceId == VoiceId).ToList() ?? [], r => r.ItemId, a => a.ItemId,
            a => new AnsweredRow(_owner, a), (r, a) => r.Update(a));

    /// <summary>The references, suggestions and count, from the Host; asked again after every answer.</summary>
    public async Task LoadAsync()
    {
        try
        {
            _detail = await _owner.Shell.Client.VoiceAsync(_owner.ProjectId, VoiceId);
            _loaded = true;
            Named.Update(_detail.Named);
            ListSync.Sync(References, _detail.References, r => r.Id, p => p.Id, p => new ReferenceRow(_owner, p), (r, p) => r.Update(p));
            UpdateVoice();
        }
        catch (HostApiException ex) when (ex.Code == ErrorCodes.VoiceNotFound)
        {
            // Removed a moment ago: the tab's refresh chooses another entry.
        }
        catch (HostApiException ex)
        {
            Error = VoiceText.Error(ex);
        }
    }

    protected override void OnLanguageChanged()
    {
        foreach (var row in PhraseRows) row.Relocalize();
        foreach (var row in Answered) row.Update(row.Dto);
        foreach (var step in Steps) step.Refresh();
        base.OnLanguageChanged();
    }
}

/// <summary>The single-voice question (52 A, D85): three samples, «¿Todo el audio de esta fuente es
/// de…?» with a name (a list when the project has characters), «Sí, todo es de X» and «No, hay más voces».</summary>
public sealed class QuestionPanel : ObservableObject, IPhrasePanel
{
    readonly VoicesViewModel _owner;
    SingleVoiceQuestionDto _dto;
    string _name = "";
    bool _nameEdited;
    bool _busy;
    string? _error;

    public QuestionPanel(VoicesViewModel owner, SingleVoiceQuestionDto dto) : base(followLanguage: true)
    {
        _owner = owner;
        _dto = dto;
        YesCommand = new RelayCommand(async () => await AnswerAsync(), () => !_busy && Name.Trim().Length > 0);
        NoCommand = new RelayCommand(async () => await DeclineAsync(), () => !_busy);
        Update(dto);
    }

    public Guid ItemId => _dto.ItemId;
    public ObservableCollection<PhraseRow> Samples { get; } = [];
    public IEnumerable<PhraseRow> PhraseRows => Samples;
    public ICommand YesCommand { get; }
    public ICommand NoCommand { get; }

    public string Title => Loc.Format("Voices.Question.Title", ("name", _dto.ItemName));
    public bool HasCharacters => _owner.Data is { Voices.Count: > 0 };
    public IReadOnlyList<string> CharacterNames => _owner.Data?.Voices.Select(v => v.Name).ToList() ?? [];

    public string Name
    {
        get => _name;
        set
        {
            if (!Set(ref _name, value ?? "")) return;
            _nameEdited = true;
            Error = null;
            Raise(nameof(YesText));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public string YesText => Name.Trim().Length > 0 ? Loc.Format("Voices.Question.Yes", ("name", Name.Trim())) : Loc.Text("Voices.Question.YesEmpty");

    public string? Error
    {
        get => _error;
        private set { Set(ref _error, value); Raise(nameof(HasError)); }
    }

    public bool HasError => Error is not null;

    public void Update(SingleVoiceQuestionDto dto)
    {
        _dto = dto;
        ListSync.Sync(Samples, dto.Samples, r => r.Id, p => p.Id, p => new PhraseRow(_owner, p), (r, p) => r.Update(p));
        // A character whose references resemble the voice is proposed by name, until the user types.
        if (!_nameEdited && dto.SuggestedVoiceId is { } suggested && _owner.Data?.Voices.FirstOrDefault(v => v.Id == suggested) is { } voice)
            _name = voice.Name;
        Raise(string.Empty);
    }

    async Task AnswerAsync()
    {
        _busy = true;
        Error = null;
        try
        {
            var name = Name.Trim();
            var match = _owner.Data?.Voices.FirstOrDefault(v => string.Equals(v.Name, name, StringComparison.OrdinalIgnoreCase));
            await _owner.AnswerAsync(ItemId, match?.Id, match is null ? name : null);
        }
        catch (HostApiException ex)
        {
            Error = VoiceText.NameError(ex);
        }
        finally
        {
            _busy = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    async Task DeclineAsync()
    {
        _busy = true;
        Error = null;
        try { await _owner.DeclineAsync(ItemId); }
        catch (HostApiException ex) { Error = VoiceText.Error(ex); }
        finally
        {
            _busy = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    protected override void OnLanguageChanged()
    {
        foreach (var row in Samples) row.Relocalize();
        base.OnLanguageChanged();
    }
}

/// <summary>The project's «Voces» tab (S4, screen 51 A with 52 A, D85–D88): characters on the left with
/// «Muestras por asignar» and the single-voice questions (D90); on the right the
/// selected entry. It also gives the project page its badge and its «Voces por confirmar» pill, so it is
/// refreshed on «voices.changed» and «sources.changed» even while another tab shows.</summary>
public sealed class VoicesViewModel : ObservableObject
{
    public const int PoolSize = 24;

    readonly ShellViewModel _shell;
    readonly ProjectViewModel _project;
    readonly DispatcherTimer _refreshSoon;
    readonly Dictionary<Guid, PreparationState> _stages = [];
    ProjectVoicesDto? _data;
    int _poolSize = PoolSize;
    bool _refreshing;
    bool _refreshAgain;
    VoiceSelection? _selection;
    // A character to select as soon as the data has it: one just added, or answered for by name.
    VoiceSelection? _wanted;
    string? _wantedName;
    object? _panel;

    public VoicesViewModel(ShellViewModel shell, ProjectViewModel project) : base(followLanguage: true)
    {
        _shell = shell;
        _project = project;
        Player = new PhrasePlayer((item, start, length, stop) => shell.Client.AudioAsync(project.Item.Id, item, start, length, stop));
        Player.Changed += () => { foreach (var row in PanelRows) row.RefreshPlaying(); };
        Player.Failed += id => { if (PanelRows.FirstOrDefault(r => r.Id == id) is { } row) row.Error = Loc.Text("Voices.PlayFailed"); };
        AddCommand = new RelayCommand(async () => await AddCharacterAsync());
        ShowModelsCommand = shell.ShowModelsCommand;
        ShowSourcesCommand = new RelayCommand(() => project.IsSourcesTab = true);
        ShowExtractionCommand = new RelayCommand(ShowExtraction);
        _refreshSoon = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _refreshSoon.Tick += async (_, _) => { _refreshSoon.Stop(); if (!_project.Closed) await RefreshAsync(); };
    }

    public ShellViewModel Shell => _shell;
    public Guid ProjectId => _project.Item.Id;
    /// <summary>Voces is the tab on the screen, not one behind another.</summary>
    public bool IsShown => _project.IsVoicesTab;
    public PhrasePlayer Player { get; }
    /// <summary>D224: the cards of the panel shown, «Muestras por asignar» or a character's suggestions.</summary>
    public DeckPanel? Deck => (_panel as PoolPanel)?.Deck ?? (_panel as CharacterPanel)?.Deck;
    public ProjectVoicesDto? Data => _data;
    public ObservableCollection<VoiceEntry> Characters { get; } = [];
    public ObservableCollection<VoiceEntry> Pending { get; } = [];
    public ICommand AddCommand { get; }
    public ICommand ShowModelsCommand { get; }
    public ICommand ShowSourcesCommand { get; }
    public ICommand ShowExtractionCommand { get; }

    IEnumerable<PhraseRow> PanelRows => (Panel as IPhrasePanel)?.PhraseRows ?? [];

    /// <summary>The right side: a <see cref="PoolPanel"/>, <see cref="CharacterPanel"/> or <see cref="QuestionPanel"/>.</summary>
    /// <summary>The character whose meter stays at the foot of the page, outside the list that scrolls (D91).</summary>
    public CharacterPanel? MeterPanel => _panel as CharacterPanel;
    public bool HasMeter => MeterPanel is not null;

    public object? Panel
    {
        get => _panel;
        private set
        {
            var old = Deck;
            var oldVoice = _panel as NewVoicePanel;
            if (!Set(ref _panel, value)) return;
            Player.Stop();
            old?.Close();
            oldVoice?.Close();
            Raise(nameof(IsQuestion));
            Raise(nameof(MeterPanel));
            Raise(nameof(HasMeter));
        }
    }

    /// <summary>The question's card fills the panel (52 A), and so does a possible new character's (225 A2).</summary>
    public bool IsQuestion => Panel is QuestionPanel or NewVoicePanel;
    public bool Loaded => _data is not null;
    public bool HasCharacters => _data is { Voices.Count: > 0 };
    public string NoCharactersText => Loc.Text(_data is { Questions.Count: > 0 } ? "Voices.NoCharactersQuestion" : "Voices.NoCharacters");
    public int CharacterCount => _data?.Voices.Count ?? 0;

    /// <summary>The voices need the user: a question, a character with fewer references than needed and no
    /// answered source, or prepared files and no characters yet.</summary>
    public bool NeedsAttention => _data is { } data && (data.Questions.Count > 0
        || data.Voices.Any(v => v.State == VoiceState.NoReferences || v.State == VoiceState.NeedsMore && v.AnsweredSources == 0)
        || data.ItemsPrepared > 0 && data.Voices.Count == 0);

    // ------------------------------------------------------------------ how many characters are ready (D314, 264 C)

    public bool HasReady => _data?.Enough is { Ready: > 0 };
    public string ReadyTitle => Loc.Plural("Voices.Ready", CharacterCount, ("ready", _data?.Enough?.Ready ?? 0));
    public string ReadyText
    {
        get
        {
            var voices = _data?.Voices ?? [];
            if (voices.All(VoiceText.HasEnough)) return Loc.Text("Voices.Ready.All");
            var missing = voices.Where(v => v.State is VoiceState.NoReferences or VoiceState.NeedsMore).ToList();
            return missing.Count switch
            {
                0 => Loc.Text("Voices.Ready.Others"),
                1 => Loc.Format("Voices.Ready.MissingName", ("name", missing[0].Name)),
                _ => Loc.Plural("Voices.Ready.Missing", missing.Count),
            };
        }
    }

    /// <summary>The character shown needs no more answers.</summary>
    public bool SelectedHasEnough => _selection is { Kind: VoiceEntryKind.Character } shown && VoiceText.HasEnough(_data?.Voices.FirstOrDefault(v => v.Id == shown.Id));

    // ------------------------------------------------------------------ page conditions (51 sheet)

    /// <summary>Case 2: the audio models are not installed, so nothing is prepared.</summary>
    public bool ModelsMissing => _data is { ModelsReady: false };
    public string ModelsText => _shell.Models.Downloading
        ? Loc.Format("Voices.Models.Downloading", ("percent", _shell.Models.PercentText))
        : Loc.Text("Voices.Models.Text");

    /// <summary>Case 3: the audio engine closed and the file is prepared again.</summary>
    public bool Restarted => _data?.RestartedItem is not null;
    public string RestartedText => Loc.Format("Voices.Restarted.Text", ("file", _data?.RestartedItem ?? ""));

    void RaisePage()
    {
        foreach (var name in new[] { nameof(Loaded), nameof(HasCharacters), nameof(NoCharactersText), nameof(CharacterCount), nameof(NeedsAttention),
                     nameof(ModelsMissing), nameof(ModelsText), nameof(Restarted), nameof(RestartedText),
                     nameof(HasReady), nameof(ReadyTitle), nameof(ReadyText) })
            Raise(name);
    }

    /// <summary>The models download moved: the case 2 percentage follows.</summary>
    public void OnModelsProgress()
    {
        if (ModelsMissing) Raise(nameof(ModelsText));
    }

    // ------------------------------------------------------------------ selection

    public bool IsSelected(VoiceEntry entry) => _selection == new VoiceSelection(entry.Kind, entry.Id);

    /// <summary>The user's choice in the left panel.</summary>
    public void Select(VoiceEntry entry)
    {
        _wanted = null;
        _wantedName = null;
        Select(new VoiceSelection(entry.Kind, entry.Id));
    }

    /// <summary>D307: «Ver las muestras», when nobody says the character's name.</summary>
    public void ShowPool() => Select(new VoiceSelection(VoiceEntryKind.Pool, Guid.Empty));

    /// <summary>D314: «Seguir con X», the character more answers help most.</summary>
    public void ShowCharacter(Guid id) => Select(new VoiceSelection(VoiceEntryKind.Character, id));

    /// <summary>D314: «Ir a Extracción».</summary>
    public void ShowExtraction() => _project.IsExtractionTab = true;

    void Select(VoiceSelection selection)
    {
        if (_selection == selection) return;
        _selection = selection;
        foreach (var each in Characters.Concat(Pending)) each.Refresh();
        BuildPanel();
        _ = LoadPanelAsync();
    }

    bool Exists(VoiceSelection selection) => _data is { } data && selection.Kind switch
    {
        VoiceEntryKind.Character => data.Voices.Any(v => v.Id == selection.Id),
        VoiceEntryKind.Question => data.Questions.Any(q => q.ItemId == selection.Id),
        VoiceEntryKind.NewVoice => data.NewVoices?.Any(n => n.Id == selection.Id) == true,
        _ => true,
    };

    /// <summary>«Muestras por asignar» when it has samples, else what asks first, else the first character.</summary>
    VoiceSelection DefaultSelection()
    {
        var data = _data!;
        if (data.Pool.Count > 0) return new(VoiceEntryKind.Pool, Guid.Empty);
        if (data.Questions.Count > 0) return new(VoiceEntryKind.Question, data.Questions[0].ItemId);
        if (data.Voices.Count > 0) return new(VoiceEntryKind.Character, data.Voices[0].Id);
        return new(VoiceEntryKind.Pool, Guid.Empty);
    }

    // ------------------------------------------------------------------ refresh

    /// <summary>A Host event asks for a refresh: at most one every 400 ms.</summary>
    public void RefreshSoon()
    {
        if (!_refreshSoon.IsEnabled) _refreshSoon.Start();
    }

    /// <summary>«preparation.progress»: the tab refreshes when a file changes stage (the percentage alone
    /// changes nothing here).</summary>
    public void OnPreparation(Guid item, PreparationState stage)
    {
        if (_stages.TryGetValue(item, out var known) && known == stage) return;
        _stages[item] = stage;
        if (_project.IsVoicesTab) RefreshSoon();
    }

    /// <summary>Refreshes from the Host; calls that arrive while one runs are folded into one more.</summary>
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
                _data = await _shell.Client.VoicesAsync(ProjectId, _poolSize);
                Rebuild();
                // 164 A: the answers of the card's moment follow.
                _ = Deck?.RefreshPhrasesAsync();
                RaisePage();
                _project.OnVoicesChanged();
                if (_project.IsVoicesTab) await LoadPanelAsync();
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

    /// <summary>Updates the left lists and the right panel in place, keeping the selection when it still exists.</summary>
    void Rebuild()
    {
        if (_data is null) return;
        ListSync.Sync(Characters, _data.Voices, e => e.Id, v => v.Id, v => new VoiceEntry(this, VoiceEntryKind.Character, v.Id), (e, _) => e.Refresh());
        var pending = new List<VoiceSelection> { new(VoiceEntryKind.Pool, Guid.Empty) };
        // D278 (225 A2): the voices I keep saying «No» to, under «Muestras por asignar».
        pending.AddRange((_data.NewVoices ?? []).Select(n => new VoiceSelection(VoiceEntryKind.NewVoice, n.Id)));
        pending.AddRange(_data.Questions.Select(q => new VoiceSelection(VoiceEntryKind.Question, q.ItemId)));
        ListSync.Sync(Pending, pending, e => new VoiceSelection(e.Kind, e.Id), p => p, p => new VoiceEntry(this, p.Kind, p.Id), (e, _) => e.Refresh());
        if (_wantedName is { } name && _data.Voices.FirstOrDefault(v => string.Equals(v.Name, name, StringComparison.OrdinalIgnoreCase)) is { } named)
        {
            _wanted = new VoiceSelection(VoiceEntryKind.Character, named.Id);
            _wantedName = null;
        }
        if (_wanted is { } wanted && Exists(wanted))
        {
            _selection = wanted;
            _wanted = null;
            foreach (var each in Characters.Concat(Pending)) each.Refresh();
        }
        if (_selection is not { } selection || !Exists(selection))
        {
            _selection = DefaultSelection();
            foreach (var each in Characters.Concat(Pending)) each.Refresh();
        }
        BuildPanel();
    }

    void BuildPanel()
    {
        if (_data is null || _selection is not { } selection) return;
        switch (selection.Kind)
        {
            case VoiceEntryKind.Character:
                if (Panel is CharacterPanel character && character.VoiceId == selection.Id) character.UpdateVoice();
                else Panel = new CharacterPanel(this, selection.Id);
                break;
            case VoiceEntryKind.Question:
                var question = _data.Questions.First(q => q.ItemId == selection.Id);
                if (Panel is QuestionPanel asking && asking.ItemId == selection.Id) asking.Update(question);
                else Panel = new QuestionPanel(this, question);
                break;
            case VoiceEntryKind.NewVoice:
                var voice = _data.NewVoices!.First(n => n.Id == selection.Id);
                if (Panel is NewVoicePanel offered && offered.Id == selection.Id) offered.Update(voice);
                else Panel = new NewVoicePanel(this, voice);
                break;
            default:
                if (Panel is PoolPanel pool) pool.Update();
                else Panel = new PoolPanel(this);
                break;
        }
    }

    /// <summary>What the right panel loads on its own: a character's detail.</summary>
    Task LoadPanelAsync() => Panel is CharacterPanel character ? character.LoadAsync() : Task.CompletedTask;

    /// <summary>What a question's source is: «Enlace de YouTube», «Archivo de vídeo o audio» or «Episodio».</summary>
    public string KindText(SingleVoiceQuestionDto question) => question.SourceKind switch
    {
        SourceKind.Folder => Loc.Text("Sources.Kind.Episode"),
        SourceKind.Link => _project.Sources.Rows.FirstOrDefault(r => r.Id == question.SourceId)?.TypeText ?? Loc.Text("Sources.Kind.Link"),
        _ => Loc.Text("Sources.Kind.File"),
    };

    /// <summary>The tab is shown: the video closed when it was left is opened again, and the data is read.</summary>
    public void Enter()
    {
        Deck?.Open();
        (Panel as NewVoicePanel)?.Video.Open();
        _ = RefreshAsync();
    }

    /// <summary>The tab or the page goes away: playback stops and lets the audio copy go.</summary>
    public void Leave()
    {
        Player.Close();
        Deck?.Close();
        (Panel as NewVoicePanel)?.Close();
        Notice = null;
    }

    /// <summary>▶ on a row outside the deck: its audio, and the deck's video stops; ■ stops it.</summary>
    public void TogglePhrase(PhraseDto phrase)
    {
        Deck?.Quiet();
        Player.Toggle(phrase);
    }

    protected override void OnLanguageChanged()
    {
        foreach (var each in Characters.Concat(Pending)) each.Refresh();
        base.OnLanguageChanged();
    }

    // ------------------------------------------------------------------ actions

    /// <summary>«Otras 10»: ten more samples in «Muestras por asignar».</summary>
    public Task MorePoolAsync()
    {
        _poolSize += 10;
        return RefreshAsync();
    }

    /// <summary>A label for a phrase (D87 point 4); null when it worked. «+ Otro personaje» gives a name.</summary>
    /// <param name="saved">Called once the Host has stored the answer, before the tab reads it again.</param>
    public async Task<HostApiException?> LabelAsync(string phraseId, PhraseLabelKind? kind, Guid? voiceId, string? newName, Action? saved = null)
    {
        // A suggestion that leaves the list stops sounding (review 4).
        if (Player.PlayingId == phraseId) Player.Stop();
        try
        {
            await _shell.Client.SetPhraseLabelAsync(ProjectId, phraseId, new PhraseLabelRequest(kind, voiceId, newName));
        }
        catch (HostApiException ex)
        {
            if (!VoiceText.NameCodes.Contains(ex.Code)) await RefreshAsync();
            return ex;
        }
        saved?.Invoke();
        await RefreshAsync();
        return null;
    }

    async Task AddCharacterAsync()
    {
        var voice = await _shell.Dialogs.AddVoiceAsync(_shell, ProjectId);
        if (voice is null) return;
        _wanted = new VoiceSelection(VoiceEntryKind.Character, voice.Id);
        await RefreshAsync();
    }

    public async Task RenameAsync(VoiceDto voice)
    {
        if (await _shell.Dialogs.RenameVoiceAsync(_shell, ProjectId, voice) is not null) await RefreshAsync();
    }

    /// <summary>Asks first, with «Cancelar» as the default (51 sheet, case 7).</summary>
    public async Task RemoveAsync(VoiceDto voice)
    {
        var text = voice.References > 0 ? Loc.Plural("Voices.Remove.Text", voice.References) : Loc.Text("Voices.Remove.TextNone");
        if (voice.AnsweredSources > 0) text += " " + Loc.Format("Voices.Remove.Answers", ("name", voice.Name));
        var removed = await _shell.Dialogs.ConfirmAsync(_shell, Loc.Text("Voices.Remove.Caption"), Loc.Format("Voices.Remove.Question", ("name", voice.Name)),
            text, Loc.Text("Voices.Remove.Action"), danger: true, () => _shell.Client.RemoveVoiceAsync(ProjectId, voice.Id));
        if (!removed) return;
        _selection = null;
        await RefreshAsync();
    }

    /// <summary>«Sí, todo es de X» (D85): the character afterwards shows the answer with «Cambiar la respuesta».</summary>
    public async Task AnswerAsync(Guid itemId, Guid? voiceId, string? newName)
    {
        await _shell.Client.AnswerSourceAsync(ProjectId, itemId, new SourceAnswerRequest(voiceId, newName));
        if (voiceId is { } id) _wanted = new VoiceSelection(VoiceEntryKind.Character, id);
        else _wantedName = newName;
        await RefreshAsync();
    }

    /// <summary>«No, hay más voces»: the file's samples join «Muestras por asignar».</summary>
    public async Task DeclineAsync(Guid itemId)
    {
        await _shell.Client.DeclineSingleVoiceAsync(ProjectId, itemId);
        _selection = null;
        await RefreshAsync();
    }

    // ------------------------------------------------------------------ D278: a voice I keep saying «No» to (225 A2, 226)

    NewVoiceNotice? _notice;

    /// <summary>«X creado con sus N frases como referencias · Deshacer», after a possible new character was named.</summary>
    public NewVoiceNotice? Notice
    {
        get => _notice;
        private set { Set(ref _notice, value); Raise(nameof(HasNotice)); }
    }

    public bool HasNotice => _notice is not null;

    /// <summary>Its «No» become the references of a new character, or of the one named; that character is shown next.</summary>
    public async Task NameNewVoiceAsync(NewVoiceDto voice, Guid? voiceId, string? newName)
    {
        var named = await _shell.Client.NameNewVoiceAsync(ProjectId, new NewVoiceNameRequest(voice.PhraseIds, voiceId, newName));
        Notice = new NewVoiceNotice(this, named.Id, voiceId is null
            ? Loc.Plural("Voices.NewVoice.Created", voice.PhraseIds.Count, ("name", named.Name))
            : Loc.Plural("Voices.NewVoice.Added", voice.PhraseIds.Count, ("name", named.Name)));
        _wanted = new VoiceSelection(VoiceEntryKind.Character, named.Id);
        await RefreshAsync();
    }

    /// <summary>«Deshacer»: its «No» come back, and the character goes when the naming created it.</summary>
    public async Task UndoNewVoiceAsync(Guid voiceId)
    {
        try { await _shell.Client.UndoNewVoiceAsync(ProjectId, voiceId); }
        catch (HostApiException ex) { _shell.ShowError(ex); }
        Notice = null;
        _selection = null;
        await RefreshAsync();
    }

    /// <summary>«No me interesa»: the voice is not offered again with these «No».</summary>
    public async Task SetAsideNewVoiceAsync(NewVoiceDto voice)
    {
        await _shell.Client.SetAsideNewVoiceAsync(ProjectId, voice.PhraseIds);
        _selection = null;
        await RefreshAsync();
    }

    /// <summary>«Cambiar la respuesta»: the file asks again; null when it worked.</summary>
    public async Task<HostApiException?> UndoAnswerAsync(Guid itemId)
    {
        try { await _shell.Client.AnswerSourceAsync(ProjectId, itemId, new SourceAnswerRequest(null, null)); }
        catch (HostApiException ex) { return ex; }
        await RefreshAsync();
        return null;
    }

}
