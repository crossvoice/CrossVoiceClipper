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

    public static string MainReason(ClipDto clip) => clip.State == ClipState.Published ? "" : clip.Reasons.Count > 0 ? Reason(clip.Reasons[0]) : Loc.Text("Clips.Reason.Other");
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
/// and state with its first reason.</summary>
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
    public string StateText => Loc.Text(IsPublished ? "Clips.State.Published" : "Clips.State.Pending");
    public Brush StateBrush => VoiceText.BrushOf(IsPublished ? "Clipper.Active" : "Clipper.Warning");
    public string Reason => ClipText.MainReason(Dto);
    public bool HasReason => Reason.Length > 0;
    public bool IsPlaying => _owner.PlayingId == Dto.Id;
    public Geometry PlayIcon => IsPlaying ? Icons.Stop : Icons.Play;
    public string PlayTooltip => Loc.Text(IsPlaying ? "Voices.Stop" : "Voices.Play");
    public ICommand PlayCommand { get; }

    public void Update(ClipDto dto)
    {
        // A record compares its reasons by reference; every refresh brings a new list (review 7).
        if (dto with { Reasons = Dto.Reasons } == Dto && dto.Reasons.SequenceEqual(Dto.Reasons)) return;
        Dto = dto;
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

/// <summary>The chosen clip's detail (62, shared): its audio, text and translation, state and main reason,
/// its data and «Cómo se decidió». Read-only until the editor comes inside the Library (D106).</summary>
public sealed class ClipDetail : ObservableObject
{
    readonly LibraryViewModel _owner;
    IReadOnlyList<float>? _peaks;
    long _position;
    string? _error;

    public ClipDetail(LibraryViewModel owner, ClipRow row)
    {
        _owner = owner;
        Row = row;
        PlayCommand = new RelayCommand(() => _owner.Toggle(Row));
    }

    public ClipRow Row { get; private set; }
    ClipDto Dto => Row.Dto;
    public string Id => Dto.Id;
    public string Title => Row.Title;
    public string Under => Row.Under;
    public bool HasUnder => Row.HasUnder;
    public bool UnderMuted => Row.UnderMuted;
    public bool IsPublished => Row.IsPublished;
    public string StateText => Row.StateText;
    public PillKind StateKind => IsPublished ? PillKind.Ok : PillKind.Warn;
    public string Reason => IsPublished ? Loc.Text("Clips.Reason.None") : Row.Reason;
    public bool IsPlaying => Row.IsPlaying;
    public Geometry PlayIcon => Row.PlayIcon;
    public string PlayTooltip => Row.PlayTooltip;
    public ICommand PlayCommand { get; }

    /// <summary>The waveform of its master, once read.</summary>
    public IReadOnlyList<float>? Peaks
    {
        get => _peaks;
        set => Set(ref _peaks, value);
    }

    /// <summary>The playhead: the waveform draws it while the clip plays.</summary>
    public long PlayheadDuration => IsPlaying ? Dto.DurationMs : 0;

    public long Position
    {
        get => _position;
        set => Set(ref _position, value);
    }

    /// <summary>Its audio could not be played (S0: the error at the action).</summary>
    public string? Error
    {
        get => _error;
        set { Set(ref _error, value); Raise(nameof(HasError)); }
    }

    public bool HasError => Error is not null;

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

    /// <summary>«Cómo se decidió», built from its reasons and its data (D24, D102).</summary>
    public IReadOnlyList<DecisionLine> Lines
    {
        get
        {
            var reasons = Dto.Reasons.ToHashSet();
            var lines = new List<DecisionLine>();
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

    public void Update(ClipRow row)
    {
        Row = row;
        Raise(string.Empty);
    }

    public void Relocalize() => Raise(string.Empty);

    public void RefreshPlaying()
    {
        Raise(nameof(IsPlaying));
        Raise(nameof(PlayIcon));
        Raise(nameof(PlayTooltip));
        Raise(nameof(PlayheadDuration));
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

public enum ClipStateFilter { All, Published, Pending }

/// <summary>The project's Library (S5, screen 62 A, D97, D105): its clips filtered by state, character,
/// category and kind, played from their masters, and the chosen clip's detail. Read-only: the editor comes
/// here in S7, with no separate Review tab (D106).</summary>
public sealed class LibraryViewModel : ObservableObject
{
    const string NoCategory = "\u0000none";
    const string RetiredCategory = "\u0000retired";
    const string Speech = "speech";
    const string Sounds = "sounds";

    readonly ShellViewModel _shell;
    readonly ProjectViewModel _project;
    readonly DispatcherTimer _refreshSoon;
    readonly DispatcherTimer _playhead;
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
    ClipRow? _selected;
    ClipDetail? _detail;

    public LibraryViewModel(ShellViewModel shell, ProjectViewModel project) : base(followLanguage: true)
    {
        _shell = shell;
        _project = project;
        AudioSource = (clip, start, length, stop) => shell.Client.ClipAudioAsync(project.Item.Id, clip, start, length, stop);
        _character = new FilterOption(null, "Clips.Filter.AllCharacters", null);
        _category = new FilterOption(null, "Clips.Filter.AllCategories", null);
        Characters = [_character];
        Categories = [_category];
        Kinds = [new FilterOption(null, "Clips.Filter.AllKinds", null), new FilterOption(Speech, "Clips.Filter.Speech", null), new FilterOption(Sounds, "Clips.Filter.Sounds", null)];
        _kind = Kinds[0];
        ShowExtractionCommand = new RelayCommand(() => project.IsExtractionTab = true);
        _player.Ended += () => SetPlaying(null);
        _player.Failed += ex =>
        {
            var id = PlayingId;
            SetPlaying(null);
            if (id is not null && Detail?.Id == id) Detail.Error = ErrorText(ex);
            if (ex is HostApiException { Code: ErrorCodes.ClipNotFound }) RefreshSoon();
        };
        _refreshSoon = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        _refreshSoon.Tick += async (_, _) => { _refreshSoon.Stop(); await RefreshAsync(); };
        _playhead = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
        _playhead.Tick += (_, _) => { if (Detail is { IsPlaying: true } detail) detail.Position = _player.PositionMs; };
    }

    public Guid ProjectId => _project.Item.Id;
    public ClipLibraryDto? Data => _data;

    /// <summary>Where a clip's samples come from: the Host's 48 kHz mono 16-bit pieces (at most 30 s each).
    /// The off-screen renders give synthetic ones.</summary>
    public Func<string, long, long, CancellationToken, Task<byte[]>> AudioSource { get; set; }

    public ObservableCollection<ClipRow> Rows { get; } = [];
    public ObservableCollection<FilterOption> Characters { get; private set; }
    public ObservableCollection<FilterOption> Categories { get; private set; }
    public IReadOnlyList<FilterOption> Kinds { get; }
    public ICommand ShowExtractionCommand { get; }

    public bool Loaded => _data is not null;
    public bool IsEmpty => _data is { Total: 0 };
    public bool HasClips => _data is { Total: > 0 };
    public bool NoMatches => HasClips && Rows.Count == 0;
    public int Total => _data?.Total ?? 0;

    // ------------------------------------------------------------------ filters (client side)

    public string AllText => Loc.Format("Clips.Filter.All", ("count", (_data?.Total ?? 0).ToString("N0", Loc.Instance.Culture)));
    public string PublishedText => Loc.Format("Clips.Filter.Published", ("count", (_data?.Published ?? 0).ToString("N0", Loc.Instance.Culture)));
    public string PendingText => Loc.Format("Clips.Filter.Pending", ("count", (_data?.Pending ?? 0).ToString("N0", Loc.Instance.Culture)));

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

    void SetState(ClipStateFilter state)
    {
        if (_state == state) return;
        _state = state;
        Raise(nameof(IsAll));
        Raise(nameof(IsPublished));
        Raise(nameof(IsPending));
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

    bool Matches(ClipDto clip) =>
        (_state == ClipStateFilter.All || (_state == ClipStateFilter.Published) == (clip.State == ClipState.Published))
        && (_character.Id is null || clip.VoiceId?.ToString("D") == _character.Id)
        && (_category.Id is null || (_category.Id switch
        {
            NoCategory => clip.CategoryId is null,
            RetiredCategory => ClipText.Retired(clip),
            _ => clip.CategoryId == _category.Id && clip.CategoryName is not null,
        }))
        && (_kind.Id is null || (_kind.Id == Sounds) == (clip.Kind == ClipKind.Sound));

    void Filter()
    {
        var shown = _all.Where(r => Matches(r.Dto)).ToList();
        ListSync.Sync(Rows, shown, r => r.Id, r => r.Id, r => r, (_, _) => { });
        if (_selected is null || !Rows.Contains(_selected)) Selected = Rows.FirstOrDefault();
        Raise(nameof(NoMatches));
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

    // ------------------------------------------------------------------ selection and detail

    public ClipRow? Selected
    {
        get => _selected;
        set
        {
            if (!Set(ref _selected, value)) return;
            if (PlayingId is not null && PlayingId != value?.Id) Stop();
            Detail = value is null ? null : new ClipDetail(this, value);
        }
    }

    public ClipDetail? Detail
    {
        get => _detail;
        private set
        {
            if (!Set(ref _detail, value)) return;
            Raise(nameof(HasDetail));
            if (value is not null && Visible) _ = LoadPeaksAsync(value);
        }
    }

    public bool HasDetail => Detail is not null;

    /// <summary>Waveforms are read only while the Library shows (review 7).</summary>
    bool Visible => _project.IsLibraryTab;

    async Task LoadPeaksAsync(ClipDetail detail)
    {
        if (_peaks.TryGetValue(detail.Id, out var known))
        {
            detail.Peaks = known;
            return;
        }
        if (!_loading.Add(detail.Id)) return;
        try
        {
            var duration = Math.Clamp(detail.Row.Dto.DurationMs, 1, 30_000);
            var samples = await AudioSource(detail.Id, 0, duration, CancellationToken.None);
            var peaks = Peaks(samples, 160);
            if (_peaks.Count > 500) _peaks.Clear();
            _peaks[detail.Id] = peaks;
            if (Detail?.Id == detail.Id) Detail.Peaks = peaks;
        }
        // No waveform: the frame stays empty and the typed error says why (S0: the error at the action).
        catch (HostApiException ex)
        {
            if (Detail?.Id == detail.Id) Detail.Error = VoiceText.Error(ex);
            if (ex.Code == ErrorCodes.ClipNotFound) RefreshSoon();
        }
        finally
        {
            _loading.Remove(detail.Id);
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

    /// <summary>The clip playing now, or null.</summary>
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
        Stop();
        if (Detail is { } detail && detail.Id == row.Id) detail.Error = null;
        var id = row.Id;
        SetPlaying(id);
        _player.Play((start, length, stop) => AudioSource(id, start, length, stop), 0, row.Dto.DurationMs);
    }

    public void Stop()
    {
        _player.Stop();
        SetPlaying(null);
    }

    void SetPlaying(string? id)
    {
        if (PlayingId == id) return;
        PlayingId = id;
        foreach (var row in _all) row.RefreshPlaying();
        Detail?.RefreshPlaying();
        if (Detail is { } detail) detail.Position = 0;
        if (id is null) _playhead.Stop();
        else _playhead.Start();
    }

    /// <summary>The tab or the page goes away: playback stops.</summary>
    public void Leave() => Stop();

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
    /// scroll position stay.</summary>
    public void Apply(ClipLibraryDto data)
    {
        _data = data;
        var byId = _all.ToDictionary(r => r.Id);
        _all.Clear();
        foreach (var clip in data.Clips)
        {
            if (byId.TryGetValue(clip.Id, out var row)) row.Update(clip);
            else row = new ClipRow(this, clip);
            _all.Add(row);
        }
        if (PlayingId is not null && _all.All(r => r.Id != PlayingId)) Stop();
        RebuildOptions(data);
        Filter();
        Detail?.Update(Detail.Row);
        // The tab just showed: the chosen clip's waveform is read now.
        if (Visible && Detail is { Peaks: null } shown) _ = LoadPeaksAsync(shown);
        foreach (var name in new[] { nameof(Loaded), nameof(IsEmpty), nameof(HasClips), nameof(NoMatches), nameof(Total), nameof(AllText), nameof(PublishedText), nameof(PendingText) })
            Raise(name);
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
