using System.Collections.ObjectModel;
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

/// <summary>D278 (225 A2): one phrase's moment in its video, as the deck shows a card (163 A, D224): from 3 s before to 3 s after, cut by
/// the Host from the original file, played by a <see cref="MomentPlayer"/>, paused at its
/// start until «Reproducir». Without a video (an audio source, a failure), ▶ plays the phrase's audio.</summary>
public sealed class MomentVideo : ObservableObject
{
    readonly VoicesViewModel _owner;
    readonly MomentPlayer _media = new();
    readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromMilliseconds(100) };
    PhraseDto? _phrase;
    MomentVideoDto? _moment;
    HostApiException? _failure;
    bool _loading;
    bool _playerFailed;
    bool _playing;
    // ▶ was pressed before the video was there: it plays when it is, from this phrase or, with none, from the start (D306).
    bool _waits;
    PhraseDto? _waitsFor;
    // The phrase's video, on its way.
    CancellationTokenSource? _cut;
    long _positionMs;
    string? _openError;
    int _shown;
    // Another tab was shown, which closes the video: back in Voces it is opened again.
    bool _closed;

    public MomentVideo(VoicesViewModel owner) : base(followLanguage: true)
    {
        _owner = owner;
        _media.Ended += () => Finish(atEnd: true);
        _media.Failed += () =>
        {
            var wanted = _playing;
            Halt();
            _playerFailed = true;
            RaiseAll();
            if (wanted && _phrase is { } phrase) _owner.Player.Toggle(phrase);
        };
        _clock.Tick += (_, _) => Tick();
        PlayPauseCommand = new RelayCommand(PlayPause, () => _phrase is not null);
        RepeatCommand = new RelayCommand(() => { if (_phrase is { } phrase) PlayPhrase(phrase); }, () => _phrase is not null);
        OpenCommand = new RelayCommand(async () => await OpenAsync(), () => _moment is not null || _failure?.Code is ErrorCodes.VoiceVideoNone);
    }

    public Brush VideoBrush => _media.Brush;
    public ICommand PlayPauseCommand { get; }
    public ICommand RepeatCommand { get; }
    public ICommand OpenCommand { get; }
    public PhraseDto? Phrase => _phrase;
    public bool IsLoading => _loading;
    public bool HasVideo => _moment is not null && !_playerFailed;
    public bool HasMoment => _moment is not null;
    public bool HasFailure => _failure is not null || _playerFailed;
    public string FailureTitle => _playerFailed ? Loc.Text("Voices.Moment.PlayerFailed") : _failure is null ? "" : Display.ErrorTitle(_failure.Code, _failure.Error.Args);
    public string FailureHelp => _playerFailed || _failure is null ? "" : Display.ErrorHelp(_failure.Code, _failure.Error.Args);
    public bool HasFailureHelp => FailureHelp.Length > 0;
    public string Subtitle => _phrase is null ? "" : Loc.Format("Voices.Quote", ("text", _phrase.Text.Trim()));
    /// <summary>It plays, or it was asked to and does as soon as the video is there.</summary>
    public bool IsPlaying => _playing || _waits;
    public string PlayPauseText => Loc.Text(IsPlaying ? "Voices.Moment.Pause" : "Voices.Moment.Play");
    public Geometry PlayPauseIcon => IsPlaying ? Icons.Pause : Icons.Play;
    long WindowMs => _moment is null ? 1 : Math.Max(1, _moment.WindowEndMs - _moment.WindowStartMs);
    public GridLength PhraseBefore => new(_moment is null ? 0 : _moment.PhraseStartMs - _moment.WindowStartMs, GridUnitType.Star);
    public GridLength PhraseSpan => new(_moment is null ? 0 : _moment.PhraseEndMs - _moment.PhraseStartMs, GridUnitType.Star);
    public GridLength PhraseAfter => new(_moment is null ? 1 : _moment.WindowEndMs - _moment.PhraseEndMs, GridUnitType.Star);
    public GridLength Played => new(_positionMs, GridUnitType.Star);
    public GridLength Unplayed => new(Math.Max(0, WindowMs - _positionMs), GridUnitType.Star);
    public string WhereText => _phrase is null ? "" : Loc.Format("Voices.Moment.Where", ("item", _phrase.ItemName), ("time", SourceText.Clock(_phrase.StartMs)));
    public string OpenHint => _phrase is null ? "" : Loc.Format("Voices.Moment.OpenHint", ("time", SourceText.Clock(_phrase.StartMs)));
    public string? OpenError
    {
        get => _openError;
        private set { Set(ref _openError, value); Raise(nameof(HasOpenError)); }
    }
    public bool HasOpenError => _openError is not null;

    /// <summary>A phrase's moment, cut (or found) and shown at its start, paused.</summary>
    public void Show(PhraseDto phrase, bool play = false)
    {
        if (_phrase?.Id == phrase.Id)
        {
            if (play) PlayPhrase(phrase);
            return;
        }
        Halt();
        GiveUp();
        (_waits, _waitsFor) = play && !_closed ? (true, phrase) : (false, null);
        _media.Close();
        _phrase = phrase;
        _moment = null;
        _failure = null;
        _playerFailed = false;
        _positionMs = 0;
        OpenError = null;
        if (!_closed) _owner.Player.Stop();
        RaiseAll();
        // With another tab or panel shown, its video waits for Open.
        if (!_closed) _ = PrepareAsync(phrase);
    }

    /// <summary>Another phrase is shown, or none: its video, if it was still on its way, is not waited for.</summary>
    void GiveUp()
    {
        _shown++;
        _loading = false;
        _cut?.Cancel();
        _cut = null;
    }

    async Task PrepareAsync(PhraseDto phrase)
    {
        GiveUp();
        var shown = _shown;
        var stop = _cut = new CancellationTokenSource();
        _loading = true;
        RaiseAll();
        try
        {
            var moment = await _owner.Shell.Client.MomentVideoAsync(_owner.ProjectId, phrase.ItemId, phrase.StartMs, phrase.EndMs, stop.Token);
            if (shown != _shown) return;
            _moment = moment;
            _media.Open(moment.VideoPath);
        }
        catch (HostApiException ex)
        {
            if (shown != _shown) return;
            _failure = ex;
        }
        catch (OperationCanceledException) when (shown != _shown) { return; }
        _loading = false;
        if (_waits)
        {
            var from = _waitsFor;
            (_waits, _waitsFor) = (false, null);
            if (from is null && _moment is not null) Start(0);
            else PlayPhrase(from ?? phrase);
        }
        RaiseAll();
    }

    /// <summary>The video from the phrase's start, or its audio without a video.</summary>
    public void PlayPhrase(PhraseDto phrase)
    {
        if (_loading) { Wait(phrase); return; }
        if (_moment is null || _playerFailed)
        {
            Halt();
            RaiseAll();
            _owner.Player.Toggle(phrase);
            return;
        }
        Start(Math.Clamp(phrase.StartMs - _moment.WindowStartMs, 0, WindowMs));
    }

    void PlayPause()
    {
        if (_phrase is not { } phrase) return;
        if (_loading)
        {
            if (!_waits) { Wait(null); return; }
            (_waits, _waitsFor) = (false, null);
            RaiseAll();
            return;
        }
        if (_moment is null || _playerFailed) { _owner.Player.Toggle(phrase); return; }
        if (_playing) { Finish(atEnd: false); return; }
        Start(_positionMs >= WindowMs - 50 ? 0 : _positionMs);
    }

    void Wait(PhraseDto? from)
    {
        _owner.Player.Stop();
        (_waits, _waitsFor) = (true, from);
        RaiseAll();
    }

    void Start(long positionMs)
    {
        _owner.Player.Stop();
        _media.Position = TimeSpan.FromMilliseconds(positionMs);
        _positionMs = positionMs;
        _media.Play();
        _playing = true;
        _clock.Start();
        RaiseAll();
    }

    void Halt()
    {
        _clock.Stop();
        if (_playing) _media.Pause();
        _playing = false;
        (_waits, _waitsFor) = (false, null);
    }

    void Finish(bool atEnd)
    {
        if (atEnd) _positionMs = WindowMs;
        Halt();
        RaiseAll();
    }

    void Tick()
    {
        _positionMs = (long)_media.Position.TotalMilliseconds;
        if (_positionMs >= WindowMs) { Finish(atEnd: true); return; }
        Raise(nameof(Played));
        Raise(nameof(Unplayed));
    }

    async Task OpenAsync()
    {
        if (_phrase is null) return;
        OpenError = null;
        try { await _owner.Shell.Client.OpenOriginalAsync(_owner.ProjectId, _phrase.ItemId); }
        catch (HostApiException ex) { OpenError = VoiceText.Error(ex); }
    }

    /// <summary>Back in the tab: the phrase's video, closed when it was left, is opened again.</summary>
    public void Open()
    {
        if (!_closed) return;
        _closed = false;
        if (_phrase is not { } phrase) return;
        (_moment, _failure, _playerFailed, _positionMs) = (null, null, false, 0);
        _ = PrepareAsync(phrase);
    }

    /// <summary>The panel or the tab goes away: nothing plays and nothing stays open, until <see cref="Open"/>.</summary>
    public void Close()
    {
        GiveUp();
        _closed = true;
        Halt();
        _media.Close();
    }

    void RaiseAll()
    {
        Raise(string.Empty);
        CommandManager.InvalidateRequerySuggested();
    }
}

/// <summary>D278: one of a possible new character's «No» phrases; ▶ shows it in the panel's video.</summary>
public sealed class NewVoiceRow(VoicesViewModel owner, NewVoicePanel panel, PhraseDto dto) : PhraseRow(owner, dto)
{
    public bool IsInVideo => panel.Video.Phrase?.Id == Dto.Id;
    public override string PlayTooltipText => Loc.Text("Voices.Moment.Phrases.Play");
    protected override void Play() => panel.ShowPhrase(Dto, play: true);
}

/// <summary>D278 (225 A2): «Posible personaje nuevo», a voice I said «No» to at least three times in two files: its phrases with the
/// moment's video, as the deck shows a card, then a name for it («Crear personaje con estas N frases», or a character's name to add them
/// to it) or «No me interesa».</summary>
public sealed class NewVoicePanel : ObservableObject, IPhrasePanel
{
    readonly VoicesViewModel _owner;
    NewVoiceDto _dto;
    string _name = "";
    bool _busy;
    string? _error;

    public NewVoicePanel(VoicesViewModel owner, NewVoiceDto dto) : base(followLanguage: true)
    {
        _owner = owner;
        _dto = dto;
        Video = new MomentVideo(owner);
        // The row shown in the video is marked; the clock's ticks change nothing here.
        Video.PropertyChanged += (_, e) => { if (string.IsNullOrEmpty(e.PropertyName)) foreach (var row in Rows) row.Relocalize(); };
        CreateCommand = new RelayCommand(async () => await NameAsync(), () => !_busy && Name.Trim().Length > 0);
        AsideCommand = new RelayCommand(async () => await AsideAsync(), () => !_busy);
        Update(dto);
        if (dto.Phrases.FirstOrDefault() is { } first) Video.Show(first);
    }

    public Guid Id => _dto.Id;
    public MomentVideo Video { get; }
    public ObservableCollection<NewVoiceRow> Rows { get; } = [];
    public IEnumerable<PhraseRow> PhraseRows => Rows;
    public ICommand CreateCommand { get; }
    public ICommand AsideCommand { get; }

    /// <summary>Every «No» was said on one character's suggestions: the title names that character.</summary>
    VoiceDto? NotOf => _dto.Listed == 0 && _dto.NotOf.Count == 1 ? _owner.Data?.Voices.FirstOrDefault(v => v.Id == _dto.NotOf[0]) : null;
    string Files => Loc.Plural("Voices.NewVoice.Files", _dto.Items);
    public string Title => NotOf is { } voice
        ? Loc.Plural("Voices.NewVoice.TitleNotOf", _dto.PhraseIds.Count, ("name", voice.Name))
        : Loc.Plural("Voices.NewVoice.Title", _dto.PhraseIds.Count);
    public string Text => NotOf is { } voice
        ? Loc.Format("Voices.NewVoice.TextNotOf", ("files", Files), ("name", voice.Name))
        : Loc.Format("Voices.NewVoice.Text", ("files", Files));
    int More => Math.Max(0, _dto.PhraseIds.Count - _dto.Phrases.Count);
    public bool HasMore => More > 0;
    public string MoreText => Loc.Plural("Voices.NewVoice.More", More);
    public bool HasCharacters => _owner.Data is { Voices.Count: > 0 };
    public IReadOnlyList<string> CharacterNames => _owner.Data?.Voices.Select(v => v.Name).ToList() ?? [];

    public string Name
    {
        get => _name;
        set
        {
            if (!Set(ref _name, value ?? "")) return;
            Error = null;
            Raise(nameof(CreateText));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    VoiceDto? Existing => _owner.Data?.Voices.FirstOrDefault(v => string.Equals(v.Name, Name.Trim(), StringComparison.OrdinalIgnoreCase));
    public string CreateText => Existing is { } voice
        ? Loc.Plural("Voices.NewVoice.AddTo", _dto.PhraseIds.Count, ("name", voice.Name))
        : Loc.Plural("Voices.NewVoice.Create", _dto.PhraseIds.Count);

    public string? Error
    {
        get => _error;
        private set { Set(ref _error, value); Raise(nameof(HasError)); }
    }

    public bool HasError => Error is not null;

    public void Update(NewVoiceDto dto)
    {
        _dto = dto;
        ListSync.Sync(Rows, dto.Phrases, r => r.Id, p => p.Id, p => new NewVoiceRow(_owner, this, p), (r, p) => r.Update(p));
        Raise(string.Empty);
    }

    public void ShowPhrase(PhraseDto phrase, bool play) => Video.Show(phrase, play);

    async Task NameAsync()
    {
        _busy = true;
        Error = null;
        try
        {
            var existing = Existing;
            await _owner.NameNewVoiceAsync(_dto, existing?.Id, existing is null ? Name.Trim() : null);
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

    async Task AsideAsync()
    {
        _busy = true;
        Error = null;
        try { await _owner.SetAsideNewVoiceAsync(_dto); }
        catch (HostApiException ex) { Error = VoiceText.Error(ex); }
        finally
        {
            _busy = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public void Close() => Video.Close();

    protected override void OnLanguageChanged()
    {
        foreach (var row in Rows) row.Relocalize();
        base.OnLanguageChanged();
    }
}

/// <summary>D278 (226): after a possible new character was named, «X creado con sus N frases como referencias · Deshacer» at the top of
/// the tab, until another one is named or the tab is left.</summary>
public sealed class NewVoiceNotice(VoicesViewModel owner, Guid voiceId, string text) : ObservableObject
{
    public Guid VoiceId => voiceId;
    public string Text => text;
    public ICommand UndoCommand { get; } = new RelayCommand(async () => await owner.UndoNewVoiceAsync(voiceId));
}
