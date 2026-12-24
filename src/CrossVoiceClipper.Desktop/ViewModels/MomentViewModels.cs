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

public enum DeckKind { Pool, Suggestions }

/// <summary>N2 (165 B2, D224): «Muestras por asignar» or a character's suggestions, one card at a time. On the left the card's moment in
/// its video (163 A: from 3 s before to 3 s after, cut by the Host from the original file, played by a
/// <see cref="MomentPlayer"/>); on the right «Este momento», one list of every phrase of those seconds in time order
/// (164 A), the card's phrase highlighted with its answers numbered 1–n. Answers on any row are saved at once and never change the card:
/// «Confirmar y siguiente» (Enter) waits for the Engine's list after the answers and shows its first card not confirmed or skipped in
/// this visit, prepared and paused; «Saltar» (→) and «Anterior» (←) move without answering; «Deshacer» takes the last confirmed card
/// back. One press of ▶ is enough at any time: before the video is there, it plays as soon as it is; and while a card is looked at, the
/// next one's video is already cut (D306).</summary>
public sealed class DeckPanel : ObservableObject
{
    readonly VoicesViewModel _owner;
    readonly Func<IReadOnlyList<PhraseDto>> _cards;
    readonly Func<VoiceDto?> _voice;
    readonly Func<Task> _reload;
    readonly Func<Task>? _more;
    readonly Func<bool> _canMore;
    readonly HashSet<string> _done = [];
    readonly List<PhraseDto> _history = [];
    readonly MomentPlayer _media = new();
    readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromMilliseconds(100) };
    PhraseDto? _current;
    (PhraseDto Phrase, string Answer)? _last;
    bool _locked;
    int _shown;
    MomentVideoDto? _moment;
    HostApiException? _failure;
    bool _loading;
    bool _playerFailed;
    bool _playing;
    // ▶ was pressed before the video was there: it plays when it is, from this phrase or, with none, from the start.
    bool _waits;
    PhraseDto? _waitsFor;
    // What plays started from this phrase of the moment; none, from the card's place.
    PhraseDto? _from;
    long _positionMs;
    string? _openError;
    MomentPhrasesDto? _phrases;
    int _phrasesRun;
    // The card whose video is cut while the one before is looked at.
    string? _aheadId;
    CancellationTokenSource? _ahead;
    // The card's own video, on its way.
    CancellationTokenSource? _cut;
    // Another tab was shown, which closes the video: back in Voces it is opened again.
    bool _closed;

    /// <summary>The number of the last load of the moment's phrases started; an answer kept on screen waits for a later one.</summary>
    public long LoadsStarted => _phrasesRun;

    public DeckPanel(VoicesViewModel owner, DeckKind kind, Func<IReadOnlyList<PhraseDto>> cards, Func<VoiceDto?> voice, Func<Task> reload,
        Func<Task>? more = null, Func<bool>? canMore = null) : base(followLanguage: true)
    {
        _owner = owner;
        Kind = kind;
        _cards = cards;
        _voice = voice;
        _reload = reload;
        _more = more;
        _canMore = canMore ?? (() => false);
        _media.Ended += () => Finish(atEnd: true);
        _media.Failed += () =>
        {
            var wanted = _playing ? _from ?? _current : null;
            // While an answer is saved, what ▶ asked is the next card's.
            if (!_locked) Halt();
            _playerFailed = true;
            RaiseAll();
            if (wanted is not null) _owner.Player.Toggle(wanted);
        };
        _clock.Tick += (_, _) => Tick();
        PlayPauseCommand = new RelayCommand(PlayPause, () => _current is not null);
        RepeatCommand = new RelayCommand(() => { if (_current is { } card) PlayPhrase(card); }, () => _current is not null);
        OpenCommand = new RelayCommand(async () => await OpenAsync(), () => !_locked && (_moment is not null || _failure?.Code is ErrorCodes.VoiceVideoNone));
        SkipCommand = new RelayCommand(Skip, () => _current is not null && !_locked);
        PreviousCommand = new RelayCommand(Previous, () => _history.Count > 0 && !_locked);
        ConfirmCommand = new RelayCommand(async () => await ConfirmAsync(), () => Card?.IsAnswered == true && !_locked);
        UndoCommand = new RelayCommand(async () => await UndoAsync(), () => _last is not null && !_locked);
        OnData();
    }

    public DeckKind Kind { get; }
    public VoiceDto? Voice => _voice();
    public Brush VideoBrush => _media.Brush;
    public ICommand PlayPauseCommand { get; }
    public ICommand RepeatCommand { get; }
    public ICommand OpenCommand { get; }
    public ICommand SkipCommand { get; }
    public ICommand PreviousCommand { get; }
    public ICommand ConfirmCommand { get; }
    public ICommand UndoCommand { get; }

    /// <summary>The card's own row of the moment and the other phrases of those seconds, in time order.</summary>
    public ObservableCollection<object> Rows { get; } = [];
    public DeckCardItem? Card { get; private set; }
    public PhraseDto? Current => _current;

    public bool HasCard => _current is not null;
    public bool IsEmpty => _current is null;
    public bool IsLocked => _locked;
    public string EmptyText => Kind == DeckKind.Suggestions && Voice is { } voice
        ? Loc.Format("Voices.Deck.EmptySuggestions", ("name", voice.Name)) : Loc.Text("Voices.Deck.EmptyPool");

    int Remaining => _cards().Count(c => !_done.Contains(c.Id) && c.Id != _current?.Id);
    int Position => _done.Count + 1;
    int Total => _done.Count + (_current is null ? 0 : 1) + Remaining;
    public string ProgressText => _current is null ? "" : Kind == DeckKind.Suggestions && Voice is { } voice
        ? Loc.Format("Voices.Deck.Progress.Voice", ("name", voice.Name), ("position", Position), ("total", Total))
        : Loc.Format("Voices.Deck.Progress.Pool", ("position", Position), ("total", Total));
    public double ProgressPercent => Total > 0 ? 100.0 * Math.Min(Position, Total) / Total : 0;
    public string RepeatText => Loc.Text(Kind == DeckKind.Suggestions ? "Voices.Deck.RepeatSuggestion" : "Voices.Deck.RepeatSample");
    public bool HasLast => _last is not null;
    public string LastText => _last is { } last ? Loc.Format("Voices.Deck.Done", ("quote", Loc.Format("Voices.Quote", ("text", last.Phrase.Text.Trim()))), ("answer", last.Answer)) : "";

    // ------------------------------------------------------------------ the video

    public bool IsLoading => _loading;
    public bool HasVideo => _moment is not null && !_playerFailed;
    public bool HasMoment => _moment is not null;
    public bool HasFailure => _failure is not null || _playerFailed;
    public string FailureTitle => _playerFailed ? Loc.Text("Voices.Moment.PlayerFailed") : _failure is null ? "" : Display.ErrorTitle(_failure.Code, _failure.Error.Args);
    public string FailureHelp => _playerFailed || _failure is null ? "" : Display.ErrorHelp(_failure.Code, _failure.Error.Args);
    public bool HasFailureHelp => FailureHelp.Length > 0;
    public string Subtitle => _current is null ? "" : Loc.Format("Voices.Quote", ("text", _current.Text.Trim()));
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
    public string WhereText => _current is null ? "" : Loc.Format("Voices.Moment.Where", ("item", _current.ItemName), ("time", SourceText.Clock(_current.StartMs)));
    public string OpenHint => _current is null ? "" : Loc.Format("Voices.Moment.OpenHint", ("time", SourceText.Clock(_current.StartMs)));
    public string? OpenError
    {
        get => _openError;
        private set { Set(ref _openError, value); Raise(nameof(HasOpenError)); }
    }
    public bool HasOpenError => _openError is not null;

    // ------------------------------------------------------------------ «Este momento»

    public string MomentTitle => _phrases is null ? Loc.Text("Voices.Deck.MomentLoading")
        : Loc.Format("Voices.Deck.Moment", ("start", SourceText.Clock(_phrases.WindowStartMs)), ("end", SourceText.Clock(_phrases.WindowEndMs)));
    public string MomentCountText => _phrases is null ? "" : Loc.Plural("Voices.Deck.MomentCount", _phrases.Phrases.Count);

    // ------------------------------------------------------------------ cards

    /// <summary>The tab's data or the character's suggestions changed: the first card when there is none, the progress, the card's
    /// similarity and the rows' characters follow. The card itself never changes here.</summary>
    public void OnData()
    {
        if (_current is null && !_locked && _cards().FirstOrDefault(c => !_done.Contains(c.Id)) is { } first) Show(first);
        if (_current is { } card && _cards().FirstOrDefault(c => c.Id == card.Id) is { } fresh) Card?.UpdateCard(fresh);
        var voices = OwnerVoices();
        foreach (var row in Rows.OfType<MomentPhraseRow>()) row.Update(row.Dto, voices, load: -1);
        Card?.UpdateVoices();
        RaiseAll();
        _ = CutAheadAsync();
    }

    /// <summary>D307: the list was changed on purpose (the search near the name turned on or off, or for other names): its first card,
    /// unless the one shown has an answer to confirm.</summary>
    public void Renew()
    {
        if (_locked || Card?.IsAnswered == true) return;
        var first = _cards().FirstOrDefault(c => !_done.Contains(c.Id));
        if (first?.Id == _current?.Id) OnData();
        else Show(first);
    }

    /// <summary>Back in the tab: the card's video, closed when it was left, is opened again.</summary>
    public void Open()
    {
        if (!_closed) return;
        _closed = false;
        if (_current is not { } card) return;
        (_moment, _failure, _playerFailed, _positionMs) = (null, null, false, 0);
        _ = PrepareAsync(card);
    }

    /// <param name="play">▶ was pressed while this card was still on its way.</param>
    void Show(PhraseDto? card, bool play = false)
    {
        Halt();
        GiveUp();
        _waits = play && card is not null && !_closed;
        if (_aheadId is not null && _aheadId != card?.Id) StopAhead();
        // The card before may still be opening, or refused and about to be opened again: what it says is not this card's.
        _media.Close();
        _current = card;
        _moment = null;
        _failure = null;
        _playerFailed = false;
        _positionMs = 0;
        _phrases = null;
        OpenError = null;
        Rows.Clear();
        Card = card is null ? null : new DeckCardItem(this, card);
        if (Card is not null) Rows.Add(Card);
        if (!_closed) _owner.Player.Stop();
        RaiseAll();
        if (card is null) return;
        // With another tab or panel shown, its video waits for Open.
        if (!_closed) _ = PrepareAsync(card);
        _ = RefreshPhrasesAsync();
    }

    /// <summary>The card's moment, cut (or found) and shown at its start, paused: «Reproducir» plays it.</summary>
    async Task PrepareAsync(PhraseDto card)
    {
        GiveUp();
        var shown = _shown;
        var stop = _cut = new CancellationTokenSource();
        _loading = true;
        RaiseAll();
        try
        {
            var moment = await _owner.Shell.Client.MomentVideoAsync(_owner.ProjectId, card.ItemId, card.StartMs, card.EndMs, stop.Token);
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
        // While an answer is saved, ▶ is the next card's.
        if (_waits && !_locked)
        {
            var from = _waitsFor;
            (_waits, _waitsFor) = (false, null);
            if (from is null && _moment is not null) Start(0);
            else PlayPhrase(from ?? card);
        }
        RaiseAll();
        _ = CutAheadAsync();
    }

    /// <summary>The card is passed, or closed: its video, if it was still on its way, is not waited for, and the cut makes way for the next one.</summary>
    void GiveUp()
    {
        _shown++;
        _loading = false;
        _cut?.Cancel();
        _cut = null;
    }

    /// <summary>Once the card's video is there, the next card's is cut (or found) too, so passing to it shows it at once. An answer can
    /// change which one is next: the one no longer needed is given up.</summary>
    async Task CutAheadAsync()
    {
        if (_current is not { } card || _loading || _closed || !_owner.IsShown) return;
        var next = _cards().FirstOrDefault(c => c.Id != card.Id && !_done.Contains(c.Id));
        if (next?.Id == _aheadId) return;
        StopAhead();
        if (next is null) return;
        _aheadId = next.Id;
        var stop = _ahead = new CancellationTokenSource();
        try { await _owner.Shell.Client.MomentVideoAsync(_owner.ProjectId, next.ItemId, next.StartMs, next.EndMs, stop.Token); }
        catch (Exception ex) when (ex is HostApiException or OperationCanceledException) { }
    }

    void StopAhead()
    {
        _ahead?.Cancel();
        (_ahead, _aheadId) = (null, null);
    }

    /// <summary>Reads the window's phrases and their answers again (a new card, an answer, another tab's change).</summary>
    public async Task RefreshPhrasesAsync()
    {
        if (_current is not { } card) return;
        var run = ++_phrasesRun;
        MomentPhrasesDto dto;
        try { dto = await _owner.Shell.Client.MomentPhrasesAsync(_owner.ProjectId, card.ItemId, card.StartMs, card.EndMs); }
        catch (HostApiException) { return; }
        if (run != _phrasesRun || _current?.Id != card.Id || Card is null) return;
        _phrases = dto;
        var voices = OwnerVoices();
        var items = dto.Phrases.Any(p => p.Id == card.Id) ? dto.Phrases : [card, .. dto.Phrases];
        ListSync.Sync(Rows, items, RowKey, p => (p.Id == card.Id ? "c:" : "p:") + p.Id,
            p => p.Id == card.Id ? Card : new MomentPhraseRow(_owner, this, p, voices),
            (row, p) =>
            {
                if (row is MomentPhraseRow other) other.Update(p, voices, run);
                else if (row is DeckCardItem item) item.UpdateListed(p, run);
            });
        Raise(nameof(MomentTitle));
        Raise(nameof(MomentCountText));
        Card.RaiseSaid();
    }

    /// <summary>D307: the phrase that says the character's name is one of the rows shown.</summary>
    public bool ShowsNameOf(PhraseDto card) => card.Named is { } said && _phrases?.Phrases.Any(p => p.Id == said.PhraseId) == true;
    public bool HasPhrases => _phrases is not null;

    static string RowKey(object row) => row switch
    {
        DeckCardItem c => "c:" + c.Id,
        MomentPhraseRow r => "p:" + r.Id,
        _ => "",
    };

    void Skip()
    {
        if (_current is not { } card || _locked) return;
        _done.Add(card.Id);
        Remember(card);
        // What plays, or was asked to, is the card passed, not the next one.
        Halt();
        _ = AdvanceAsync();
    }

    void Previous()
    {
        if (_locked || _history.Count == 0) return;
        var back = _history[^1];
        _history.RemoveAt(_history.Count - 1);
        _done.Remove(back.Id);
        Show(back);
    }

    async Task ConfirmAsync()
    {
        if (_current is not { } card || Card is not { IsAnswered: true } item || _locked) return;
        _locked = true;
        _done.Add(card.Id);
        Remember(card);
        _last = (card, item.AnswerText);
        Halt();
        RaiseAll();
        // The Engine's list after the answers: each one teaches recognition, so the suggestions come back worked out again.
        try { await _reload(); } catch (HostApiException) { }
        await AdvanceAsync();
    }

    /// <summary>The first card of the list as it is now that is not done; the samples bring 10 more when none is left.</summary>
    async Task AdvanceAsync()
    {
        var next = _cards().FirstOrDefault(c => !_done.Contains(c.Id));
        if (next is null && _more is not null && _canMore())
        {
            _locked = true;
            RaiseAll();
            try { await _more(); } catch (HostApiException) { }
            next = _cards().FirstOrDefault(c => !_done.Contains(c.Id));
        }
        _locked = false;
        Show(next, play: _waits);
    }

    async Task UndoAsync()
    {
        if (_last is not { } last || _locked) return;
        var failure = await _owner.LabelAsync(last.Phrase.Id, null, null, null);
        if (failure is not null)
        {
            if (Card is { } card) card.Error = VoiceText.Error(failure);
            return;
        }
        if (_current is { } current) Remember(current);
        _done.Remove(last.Phrase.Id);
        _last = null;
        Show(last.Phrase);
    }

    void Remember(PhraseDto card)
    {
        _history.Add(card);
        if (_history.Count > 20) _history.RemoveAt(0);
    }

    /// <summary>Keys 1–n answer the card, Enter confirms, → skips, ← goes back. True when the key was the deck's.</summary>
    public bool HandleKey(Key key)
    {
        if (_current is null || Card is not { } card) return false;
        var number = key is >= Key.D1 and <= Key.D9 ? key - Key.D1 + 1 : key is >= Key.NumPad1 and <= Key.NumPad9 ? key - Key.NumPad1 + 1 : 0;
        if (number > 0)
        {
            if (number <= card.Answers.Count && !_locked) card.Answers[number - 1].Command.Execute(null);
            return number <= card.Answers.Count;
        }
        switch (key)
        {
            case Key.Enter: if (ConfirmCommand.CanExecute(null)) ConfirmCommand.Execute(null); return true;
            case Key.Right: Skip(); return true;
            case Key.Left: Previous(); return true;
            default: return false;
        }
    }

    // ------------------------------------------------------------------ playback

    /// <summary>A phrase of the moment: the video from its start (the window's start when it began before), or its audio without a video.</summary>
    public void PlayPhrase(PhraseDto phrase)
    {
        if (_locked || _loading)
        {
            // Between two cards it is the next one's, which has none of these phrases.
            Wait(_locked ? null : phrase);
            return;
        }
        if (_moment is null || _playerFailed)
        {
            Halt();
            RaiseAll();
            _owner.Player.Toggle(phrase);
            return;
        }
        Start(Math.Clamp(phrase.StartMs - _moment.WindowStartMs, 0, WindowMs), phrase);
    }

    /// <summary>Another phrase of the panel is heard: nothing of the deck plays with it, or after it.</summary>
    public void Quiet()
    {
        if (IsPlaying) Finish(atEnd: false);
    }

    void PlayPause()
    {
        if (_current is not { } card) return;
        if (_locked || _loading)
        {
            if (!_waits) { Wait(null); return; }
            (_waits, _waitsFor) = (false, null);
            RaiseAll();
            return;
        }
        if (_moment is null || _playerFailed) { _owner.Player.Toggle(card); return; }
        if (_playing) { Finish(atEnd: false); return; }
        Start(_positionMs >= WindowMs - 50 ? 0 : _positionMs);
    }

    void Wait(PhraseDto? from)
    {
        _owner.Player.Stop();
        (_waits, _waitsFor) = (true, from);
        RaiseAll();
    }

    void Start(long positionMs, PhraseDto? from = null)
    {
        _owner.Player.Stop();
        _from = from;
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
        if (_current is null) return;
        OpenError = null;
        try { await _owner.Shell.Client.OpenOriginalAsync(_owner.ProjectId, _current.ItemId); }
        catch (HostApiException ex) { OpenError = VoiceText.Error(ex); }
    }

    /// <summary>The panel or the tab goes away: nothing plays and nothing stays open, until <see cref="Open"/>.</summary>
    public void Close()
    {
        GiveUp();
        _closed = true;
        Halt();
        StopAhead();
        _media.Close();
    }

    /// <summary>The project's characters in the order every row offers them, the card's and the others': on a character's page that
    /// character goes first, which is who I am looking for (D308).</summary>
    internal IReadOnlyList<VoiceDto> OwnerVoices()
    {
        var voices = _owner.Data?.Voices ?? [];
        return Kind == DeckKind.Suggestions && Voice is { } mine ? [.. voices.OrderBy(v => v.Id != mine.Id)] : voices;
    }
    internal Task<HostApiException?> LabelAsync(string phraseId, PhraseLabelKind? kind, Guid? voiceId, string? newName, Action? saved = null) =>
        _owner.LabelAsync(phraseId, kind, voiceId, newName, saved);

    internal void RaiseAll()
    {
        Raise(string.Empty);
        CommandManager.InvalidateRequerySuggested();
    }

    protected override void OnLanguageChanged()
    {
        foreach (var row in Rows.OfType<MomentPhraseRow>()) row.Relocalize();
        Card?.Relocalize();
        base.OnLanguageChanged();
    }

    /// <summary>The first picture of a player just opened, paused at the start and without a sound: a muted instant of play draws it,
    /// and with scrubbing a paused seek keeps it drawn.</summary>
    public static void ShowFirstFrame(MediaPlayer media)
    {
        media.ScrubbingEnabled = true;
        var muted = media.IsMuted;
        media.IsMuted = true;
        media.Play();
        media.Pause();
        media.Position = TimeSpan.Zero;
        media.IsMuted = muted;
    }

    /// <summary>«8:03.7»: a phrase's time to the tenth of a second.</summary>
    public static string Tenths(long ms)
    {
        var time = TimeSpan.FromMilliseconds(ms);
        var tenth = time.Milliseconds / 100;
        return time.TotalHours >= 1 ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}.{tenth}" : $"{time.Minutes}:{time.Seconds:00}.{tenth}";
    }
}

/// <summary>One numbered answer of the card: a character, «+ Otro personaje», «No es de la lista», «Varias voces» for a sample; «Es X»,
/// «Es X, con ruido», «No está claro», «No» for a suggestion (D90–D92).</summary>
public sealed class DeckAnswer(int number, string text, PhraseLabelKind? kind, Guid? voiceId, bool isAdd, string automationId, ICommand command) : ObservableObject
{
    public int Number { get; } = number;
    public string Text { get; } = text;
    public PhraseLabelKind? Kind { get; } = kind;
    public Guid? VoiceId { get; } = voiceId;
    public bool IsAdd { get; } = isAdd;
    public string AutomationId { get; } = automationId;
    public ICommand Command { get; } = command;
    public bool IsOn { get; set { field = value; Raise(); } }
}

/// <summary>The card's own row in «Este momento»: the phrase in larger type, its similarity for a suggestion, «la sugerencia · time»,
/// its answers numbered 1–n and «Confirmar y siguiente».</summary>
public sealed class DeckCardItem : ObservableObject
{
    readonly DeckPanel _deck;
    PhraseDto _card;
    PhraseDto? _listed;
    (PhraseLabelKind? Kind, Guid? VoiceId)? _local;
    // As a row's: answers on their way, and the load started when the Host had the latest (n2.14).
    int _pending;
    long _savedAt = -1;
    bool _naming;
    string _newName = "";
    string? _nameError;
    string? _error;

    public DeckCardItem(DeckPanel deck, PhraseDto card) : base(followLanguage: false)
    {
        _deck = deck;
        _card = card;
        PlayCommand = new RelayCommand(() => deck.PlayPhrase(_card));
        ConfirmNameCommand = new RelayCommand(async () => await ConfirmNameAsync());
        CancelNameCommand = new RelayCommand(() => IsNaming = false);
        BuildAnswers();
    }

    public string Id => _card.Id;
    public NameSaidDto? Named => _card.Named;
    public ObservableCollection<DeckAnswer> Answers { get; } = [];
    public ICommand PlayCommand { get; }
    public ICommand ConfirmCommand => _deck.ConfirmCommand;
    public ICommand ConfirmNameCommand { get; }
    public ICommand CancelNameCommand { get; }
    public string Quote => Loc.Format("Voices.Quote", ("text", _card.Text.Trim()));
    public string Meta => Loc.Format("Voices.Meta", ("item", _card.ItemName), ("time", SourceText.Clock(_card.StartMs)), ("length", VoiceText.Seconds(_card.EndMs - _card.StartMs)));
    public string Tag => Loc.Format(_deck.Kind == DeckKind.Suggestions ? "Voices.Deck.Suggestion" : "Voices.Deck.Sample", ("time", DeckPanel.Tenths(_card.StartMs)));
    public string PlayTooltip => _deck.RepeatText;
    public Geometry PlayIcon => Icons.Play;
    public bool IsPlaying => false;
    public bool HasSimilarity => _deck.Kind == DeckKind.Suggestions && _deck.Voice is not null;
    /// <summary>D307: the phrase near this one that says the character's name, when it is not among the moment's.</summary>
    public string SaidText => _card.Named is { } said ? Loc.Format("Voices.Named.Said", ("time", SourceText.Clock(said.StartMs)), ("quote", Loc.Format("Voices.Quote", ("text", said.Text.Trim())))) : "";
    public bool HasSaid => _card.Named is not null && _deck.HasPhrases && !_deck.ShowsNameOf(_card);
    public void RaiseSaid() => Raise(nameof(HasSaid));
    public string SimilarityText => _deck.Voice is not { } voice ? "" : _card.Named is { } named
            ? named.Items > 1 ? Loc.Plural("Voices.Named.RepeatsFiles", named.Items) : named.Moments > 1 ? Loc.Plural("Voices.Named.RepeatsMoments", named.Moments) : Loc.Text("Voices.Named.Near")
        : _card.Attributed ? Loc.Format("Voices.Suggestion.Attributed", ("name", voice.Name))
        : Loc.Text(_card.Similarity is { } similarity && similarity >= voice.Strictness.MinSimilarity ? "Voices.Suggestion.VerySimilar" : "Voices.Suggestion.Similar");
    public PillKind SimilarityKind => _card.Attributed ? PillKind.Ok : PillKind.Info;

    PhraseLabelKind? Label => _local is { } local ? local.Kind : _listed is { } listed ? listed.Label : _card.Label;
    Guid? LabelVoice => _local is { } local ? local.VoiceId : _listed is { } listed ? listed.VoiceId : _card.VoiceId;
    public bool IsAnswered => Label is not null;
    public string AnswerText => Answers.FirstOrDefault(a => a.IsOn)?.Text ?? "";
    public string HintText => IsAnswered ? Loc.Format("Voices.Deck.Keys", ("n", Answers.Count)) : Loc.Text("Voices.Deck.NeedAnswer");

    public bool IsNaming
    {
        get => _naming;
        set
        {
            if (!Set(ref _naming, value)) return;
            if (!value) { _newName = ""; NameError = null; Raise(nameof(NewName)); }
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
    public string? Error
    {
        get => _error;
        set { Set(ref _error, value); Raise(nameof(HasError)); }
    }
    public bool HasError => Error is not null;

    void BuildAnswers()
    {
        Answers.Clear();
        var number = 0;
        if (_deck.Kind == DeckKind.Suggestions && _deck.Voice is { } voice)
        {
            Answers.Add(Answer(Loc.Format("Voices.Suggestion.Yes", ("name", voice.Name)), PhraseLabelKind.Voice, voice.Id, false, "CardAnswerYes"));
            Answers.Add(Answer(Loc.Format("Voices.Suggestion.Noisy", ("name", voice.Name)), PhraseLabelKind.Noisy, voice.Id, false, "CardAnswerNoisy"));
            Answers.Add(Answer(Loc.Text("Voices.Suggestion.Unclear"), PhraseLabelKind.Mixed, null, false, "CardAnswerUnclear"));
            Answers.Add(Answer(Loc.Text("Voices.Suggestion.No"), PhraseLabelKind.Other, voice.Id, false, "CardAnswerNo"));
            // Not the suggested character but another one: the same answer as on the moment's other rows.
            foreach (var character in _deck.OwnerVoices().Where(v => v.Id != voice.Id))
                Answers.Add(Answer(character.Name, PhraseLabelKind.Voice, character.Id, false, "CardAnswerCharacter"));
            Answers.Add(Answer(Loc.Text("Voices.Chip.Other"), null, null, true, "CardAnswerAdd"));
        }
        else
        {
            foreach (var character in _deck.OwnerVoices()) Answers.Add(Answer(character.Name, PhraseLabelKind.Voice, character.Id, false, "CardAnswerCharacter"));
            Answers.Add(Answer(Loc.Text("Voices.Chip.Other"), null, null, true, "CardAnswerAdd"));
            Answers.Add(Answer(Loc.Text("Voices.Chip.NotListed"), PhraseLabelKind.Other, null, false, "CardAnswerNotListed"));
            Answers.Add(Answer(Loc.Text("Voices.Chip.Mixed"), PhraseLabelKind.Mixed, null, false, "CardAnswerMixed"));
        }
        RefreshAnswers();

        DeckAnswer Answer(string text, PhraseLabelKind? kind, Guid? voiceId, bool isAdd, string id)
        {
            DeckAnswer? made = null;
            made = new DeckAnswer(++number, text, kind, voiceId, isAdd, id, new RelayCommand(async () => await ChooseAsync(made!)));
            return made;
        }
    }

    void RefreshAnswers()
    {
        foreach (var answer in Answers)
            answer.IsOn = !answer.IsAdd && answer.Kind switch
            {
                PhraseLabelKind.Voice when _deck.Kind == DeckKind.Pool || answer.AutomationId == "CardAnswerCharacter"
                    => Label is PhraseLabelKind.Voice or PhraseLabelKind.Noisy && LabelVoice == answer.VoiceId,
                PhraseLabelKind.Voice or PhraseLabelKind.Noisy => Label == answer.Kind && LabelVoice == answer.VoiceId,
                var kind => Label == kind,
            };
        Raise(nameof(IsAnswered));
        Raise(nameof(HintText));
        Raise(nameof(AnswerText));
        CommandManager.InvalidateRequerySuggested();
    }

    async Task ChooseAsync(DeckAnswer answer)
    {
        if (_deck.IsLocked) return;
        if (answer.IsAdd)
        {
            NewName = "";
            IsNaming = true;
            return;
        }
        Error = null;
        PhraseLabelKind? kind = answer.IsOn ? null : answer.Kind;
        Guid? voice = kind is null or PhraseLabelKind.Mixed ? null : answer.VoiceId;
        _local = (kind, voice);
        RefreshAnswers();
        _pending++;
        var failure = await _deck.LabelAsync(_card.Id, kind, voice, null, () => _savedAt = _deck.LoadsStarted);
        _pending--;
        if (failure is null) return;
        _local = null;
        RefreshAnswers();
        Error = VoiceText.Error(failure);
    }

    async Task ConfirmNameAsync()
    {
        if (_deck.IsLocked) return;
        var name = NewName.Trim();
        if (name.Length == 0) { IsNaming = false; return; }
        _pending++;
        var failure = await _deck.LabelAsync(_card.Id, PhraseLabelKind.Voice, null, name, () => _savedAt = _deck.LoadsStarted);
        _pending--;
        if (failure is null) IsNaming = false;
        else NameError = VoiceText.NameError(failure);
    }

    public void UpdateCard(PhraseDto card)
    {
        _card = card;
        Raise(string.Empty);
    }

    /// <summary>The Host's answer of the card, read with the moment's phrases: what was shown at once gives way to it once a load
    /// started after the Host saved it brings it.</summary>
    public void UpdateListed(PhraseDto listed, long load)
    {
        _listed = listed;
        if (_pending == 0 && load > _savedAt) _local = null;
        RefreshAnswers();
    }

    public void UpdateVoices()
    {
        var mine = _deck.Kind == DeckKind.Suggestions ? _deck.Voice?.Id : null;
        if (!_deck.OwnerVoices().Where(v => v.Id != mine).Select(v => (v.Id, v.Name)).SequenceEqual(Answers.Where(a => a.AutomationId == "CardAnswerCharacter").Select(a => (a.VoiceId!.Value, a.Text))))
            BuildAnswers();
        else RefreshAnswers();
    }

    public void Relocalize()
    {
        BuildAnswers();
        Raise(string.Empty);
    }
}

/// <summary>N2 (164 A): another phrase of the card's moment, with the samples' «¿Quién habla?» answers; ▶ moves the video to it.</summary>
public sealed class MomentPhraseRow(VoicesViewModel owner, DeckPanel deck, PhraseDto dto, IReadOnlyList<VoiceDto> voices) : SampleRow(owner, dto, voices)
{
    protected override (int Start, int Length)? NameAt => deck.Card?.Named is { } said && said.PhraseId == Dto.Id ? (said.Start, said.Length) : null;
    public override string Meta => DeckPanel.Tenths(Dto.StartMs);
    public override string PlayTooltipText => Loc.Text("Voices.Moment.Phrases.Play");
    protected override long LoadsStarted => deck.LoadsStarted;
    protected override bool IsLocked => deck.IsLocked;
    protected override void Play() => deck.PlayPhrase(Dto);
}
