using System.Collections.ObjectModel;
using System.Text.Json;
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

/// <summary>M8 with M7.2 (D255, D256): the assistant, a panel on the right of every page. 194 A: closed, a tab on the right edge; Ctrl + J
/// opens and closes it. 195: it pushes the page, its left edge is dragged with the mouse, a double click goes back to 460 pixels, and in a
/// narrow window it opens over the page. One conversation, kept by the Host until «+» or until Clipper closes; what a question says about
/// where I am comes from the page shown, and a request that only opens or filters comes back as a place.</summary>
public sealed partial class AssistantViewModel : ObservableObject
{
    /// <summary>195: its smallest width, the usual one a double click goes back to, and what the page keeps for itself, which is what it has
    /// in the smallest window (1180 pixels with the 180 of the navigation).</summary>
    public const double MinWidth = 360, UsualWidth = 460, PageMinWidth = 1000, RailWidth = 46;
    const string WidthKey = "assistantWidth";

    readonly ShellViewModel _shell;
    readonly DispatcherTimer _clock;
    readonly PcmPlayer _player = new();
    readonly HashSet<Guid> _went = [];
    Guid _id = Guid.NewGuid();
    AssistantConversationDto? _talk;
    AssistantDto? _info;
    ApiErrorDto? _error;
    AssistantHeard? _playing;
    double _width = Math.Max(MinWidth, DesktopPreferences.ReadNumber(WidthKey) ?? UsualWidth);
    double _room = 1420;
    /// <summary>The vertical window: the page shown keeps this much beside the panel, or the panel goes over it.</summary>
    double _pageMin = PageMinWidth;
    bool _open;
    // The panel just opened: a page asked for while it was closed is not opened now, its link is there.
    bool _opened;
    bool _sending;
    bool _menu;
    string _text = "";
    string? _pastedText;
    int _ticket;

    public AssistantViewModel(ShellViewModel shell) : base(followLanguage: true)
    {
        _shell = shell;
        AudioSource = (project, clip, start, length, stop) => shell.Client.ClipAudioAsync(project, clip, start, length, stop);
        PhraseSource = (project, request) => shell.Client.ComposedAudioAsync(project, request);
        ImageSource = (talk, image, stop) => shell.Client.GetAssistantImageAsync(talk, image, stop);
        ToggleCommand = new RelayCommand(() => IsOpen = !IsOpen, () => IsAvailable);
        NewCommand = new RelayCommand(StartNew);
        SendCommand = new RelayCommand(() => _ = SendAsync(null), () => CanSend);
        CancelCommand = new RelayCommand(() => _ = ActAsync(ct => _shell.Client.CancelAssistantAsync(_id, ct)));
        ExampleCommand = new RelayCommand(text => _ = SendAsync(text as string), _ => !IsBusy);
        MenuCommand = new RelayCommand(() => IsMenuOpen = !IsMenuOpen, () => _info is not null);
        ModelsCommand = new RelayCommand(() => _ = GoAsync(new AssistantPlaceDto(AssistantPages.Models)));
        _player.Ended += () => SetPlaying(null);
        _player.Failed += _ => SetPlaying(null);
        // 199: the seconds the model has been loading.
        _clock = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _clock.Tick += (_, _) => Turns.LastOrDefault()?.Tick();
    }

    /// <summary>Where a clip's samples come from; the off-screen renders give synthetic ones.</summary>
    public Func<Guid, string, long, long, CancellationToken, Task<byte[]>> AudioSource { get; set; }
    /// <summary>257 A: where a phrase of the Compositor's is montaged; the off-screen renders give synthetic ones.</summary>
    public Func<Guid, ComposerMontageRequest, Task<byte[]>> PhraseSource { get; set; }

    public ObservableCollection<AssistantTurn> Turns { get; } = [];
    public ICommand ToggleCommand { get; }
    public ICommand NewCommand { get; }
    public ICommand SendCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand ExampleCommand { get; }
    public ICommand MenuCommand { get; }
    public ICommand ModelsCommand { get; }

    /// <summary>The box where I write takes the keyboard.</summary>
    public event Action? FocusRequested;
    /// <summary>A question was added: the conversation goes to its end.</summary>
    public event Action? QuestionAdded;
    /// <summary>A section of the guide was unfolded: it is read from its start, so the conversation stays where it is.</summary>
    public event Action? SectionOpened;
    public void OnSectionOpened() => SectionOpened?.Invoke();

    // ------------------------------------------------------------------ the panel

    /// <summary>There is no assistant while the first start asks its questions.</summary>
    public bool IsAvailable => _shell.NavigationEnabled;

    public bool IsOpen
    {
        get => _open;
        set
        {
            if (!Set(ref _open, value)) return;
            RaisePanel();
            _ = TellAsync();
            if (value)
            {
                _opened = true;
                FocusRequested?.Invoke();
                _ = RefreshAsync();
            }
            else
            {
                IsMenuOpen = false;
                StopClip();
            }
        }
    }

    public bool ShowTab => IsAvailable && !_open;
    public bool ShowPanel => IsAvailable && _open;

    /// <summary>The widest the panel can be while the page keeps its own minimum.</summary>
    double Widest => IsOver ? Math.Max(MinWidth, _room - RailWidth) : _room - _pageMin;
    /// <summary>195: with no room beside the page, the panel opens over it.</summary>
    public bool IsOver => _room - _pageMin < MinWidth;
    public double PanelWidth => Math.Clamp(_width, MinWidth, Math.Max(MinWidth, Widest));
    /// <summary>What the panel or its tab takes from the page.</summary>
    public double ReservedWidth => !IsAvailable ? 0 : !_open ? RailWidth : IsOver ? 0 : PanelWidth;
    public double BubbleWidth => (PanelWidth - 36) * 0.86;
    /// <summary>The internet's chip keeps only its icon in a slim panel, or when the box says that the question is too long, so the box's row fits; otherwise its words are trimmed.</summary>
    public bool ShowChipWords => PanelWidth >= 420 && Over == 0;
    /// <summary>What the box's row leaves for the permission's name: the panel less its margins, the image button, the internet's chip and «Enviar».</summary>
    public double ModeWidth => Math.Max(60, PanelWidth - 176 - (ShowInternetChip ? 42 : 0));
    public string WidthText => Loc.Format("Assistant.Width.Pixels", ("width", Math.Round(PanelWidth).ToString("N0", Loc.Instance.Culture)));

    /// <summary>The width beside the navigation, for the page and the panel.</summary>
    public void SetRoom(double room)
    {
        if (room <= 0 || Math.Abs(room - _room) < 0.5) return;
        _room = room;
        RaisePanel();
    }

    public void SetPageMinimum(double minimum)
    {
        if (Math.Abs(minimum - _pageMin) < 0.5) return;
        _pageMin = minimum;
        RaisePanel();
    }

    public void SetWidth(double width, bool keep)
    {
        _width = Math.Round(Math.Clamp(width, MinWidth, Math.Max(MinWidth, Widest)));
        if (keep) DesktopPreferences.WriteNumber(WidthKey, _width);
        RaisePanel();
    }

    /// <summary>The usual width, also for a wider window than this one.</summary>
    public void ResetWidth()
    {
        _width = UsualWidth;
        DesktopPreferences.WriteNumber(WidthKey, _width);
        RaisePanel();
    }

    void RaisePanel()
    {
        foreach (var name in new[] { nameof(ShowTab), nameof(ShowPanel), nameof(IsOver), nameof(PanelWidth), nameof(ReservedWidth), nameof(BubbleWidth), nameof(WidthText), nameof(ShowChipWords), nameof(ModeWidth) }) Raise(name);
    }

    /// <summary>The first start began or ended.</summary>
    public void OnNavigationChanged()
    {
        Raise(nameof(IsAvailable));
        RaisePanel();
    }

    /// <summary>Tells the Host whether the panel is open: closed, a model loaded only for questions leaves the memory.</summary>
    async Task TellAsync()
    {
        try { await (_open ? _shell.Client.OpenAssistantAsync() : _shell.Client.CloseAssistantAsync()); }
        catch (HostApiException) { }
    }

    // ------------------------------------------------------------------ where I am

    ProjectViewModel? Project => _shell.Page as ProjectViewModel;
    public bool InProject => Project is not null;
    public string ScopeText => Project is { } project ? project.Item.Name : Loc.Text("Assistant.Scope.All");
    public Geometry ScopeIcon => InProject ? Icons.Folder : Icons.Grid;
    public string EmptyText => Project is { } project ? Loc.Format("Assistant.Empty.Project", ("project", project.Item.Name)) : Loc.Text("Assistant.Empty.All");
    public IReadOnlyList<string> Examples => (InProject ? new[] { "Example1", "Example2", "Example3", "Example6" } : ["Example7", "Example8", "Example4"]).Select(e => Loc.Text("Assistant.Empty." + e)).ToList();

    /// <summary>The page changed, or the project's name did.</summary>
    public void OnPlaceChanged()
    {
        foreach (var name in new[] { nameof(InProject), nameof(ScopeText), nameof(ScopeIcon), nameof(EmptyText), nameof(Examples) }) Raise(name);
        // A card is used in the project it was made for.
        foreach (var turn in Turns) turn.RefreshCards();
        StopClip();
    }

    public Guid? ProjectId => Project?.Item.Id;

    /// <summary>The page's name in the assistant's own words, for its question.</summary>
    string PageName => _shell.Page switch
    {
        CategoriesPageViewModel => AssistantPages.Categories,
        ModelsPageViewModel => AssistantPages.Models,
        ExportProfilesPageViewModel => AssistantPages.ExportProfiles,
        SettingsViewModel => AssistantPages.Settings,
        ProjectViewModel project => project.Tab switch
        {
            ProjectTab.Summary => AssistantPages.Summary,
            ProjectTab.Voices => AssistantPages.Voices,
            ProjectTab.Extraction => AssistantPages.Extraction,
            ProjectTab.Library => AssistantPages.Library,
            ProjectTab.Composer => AssistantPages.Composer,
            ProjectTab.Export => AssistantPages.Export,
            ProjectTab.Settings => AssistantPages.ProjectSettings,
            _ => AssistantPages.Sources,
        },
        _ => AssistantPages.Projects,
    };

    string? ClipId => Project is { IsLibraryTab: true, Library.IsClipsView: true } project ? project.Library.Selected?.Id : null;

    public Task GoAsync(AssistantPlaceDto place) => _shell.GoToAsync(place);

    /// <summary>A section of the guide in the language of the answer that links it.</summary>
    public Task<AssistantGuideSectionDto> SectionAsync(string id, string language) => _shell.Client.GetGuideSectionAsync(id, language);

    // ------------------------------------------------------------------ the conversation

    public bool HasTurns => Turns.Count > 0;

    public string Text
    {
        get => _text;
        set
        {
            if (!Set(ref _text, value ?? "")) return;
            SetError(null);
            _pasteHint = false;
            Raise(nameof(ShowPasteHint));
            RaiseSending();
        }
    }

    int Over => Math.Max(0, _text.Trim().Length - (_info?.QuestionMaxChars ?? 1200));
    public string OverText => Over > 0 ? Loc.Format("Assistant.TooLong", ("count", Over.ToString("N0", Loc.Instance.Culture))) : "";
    public bool IsBusy => _sending || Turns.LastOrDefault()?.IsWaiting == true;
    /// <summary>Images go with words or alone, once each has reached the Engine and the model reads them.</summary>
    public bool CanSend => !IsBusy && (_text.Trim().Length > 0 || _pastedText is not null || Images.Count > 0) && Over == 0 && OverPasted == 0 && _adding == 0 && (Images.Count == 0 || ImagesRead);

    /// <summary>M6.1: from so many lines on, what is pasted goes apart from the question (197 A), and is shown with its lines counted.</summary>
    const int PastedLines = 5;
    int OverPasted => Math.Max(0, (_pastedText?.Length ?? 0) - (_info?.PastedMaxChars ?? 12_000));

    /// <summary>The longer text pasted, which goes with the question apart from it, or null.</summary>
    public AssistantPasted? Pasted { get; private set; }
    public bool HasPasted => Pasted is not null;
    public string PastedHint => OverPasted > 0 ? Loc.Format("Assistant.Pasted.TooLong", ("count", OverPasted.ToString("N0", Loc.Instance.Culture))) : Loc.Text("Assistant.Pasted.Hint");
    public bool IsPastedTooLong => OverPasted > 0;

    static int LinesOf(string text) => text.Split('\n').Count(l => l.Trim().Length > 0);

    /// <summary>What is pasted in the box: a list or a longer text goes apart, and joins the one there already is; a few words stay where I write.</summary>
    public bool Paste(string text)
    {
        var clean = text.Replace("\r\n", "\n").Replace('\r', '\n').Trim();
        if (LinesOf(clean) < PastedLines && _text.Length + clean.Length <= (_info?.QuestionMaxChars ?? 1200)) return false;
        // D292: it takes the place of the images in the box, which can be brought back.
        SetImagesAside();
        SetPasted(_pastedText is null ? clean : _pastedText + "\n" + clean);
        return true;
    }

    void SetPasted(string? text)
    {
        _pastedText = text;
        Pasted = text is null ? null : new AssistantPasted(this, new AssistantWords(Loc.Instance.Language), LinesOf(text), () => Task.FromResult(text), () => SetPasted(null));
        SetError(null);
        foreach (var name in new[] { nameof(Pasted), nameof(HasPasted), nameof(ShowPasteHint) }) Raise(name);
        RaiseSending();
    }

    void RaiseSending()
    {
        foreach (var name in new[] { nameof(OverText), nameof(ShowChipWords), nameof(IsBusy), nameof(CanSend), nameof(PastedHint), nameof(IsPastedTooLong) }) Raise(name);
        CommandManager.InvalidateRequerySuggested();
    }

    public string ErrorText => _error is null ? "" : $"{Display.ErrorTitle(_error.Code, _error.Args)}. {Display.ErrorHelp(_error.Code, _error.Args)}";

    void SetError(ApiErrorDto? error)
    {
        if (ReferenceEquals(_error, error)) return;
        _error = error;
        Raise(nameof(ErrorText));
    }

    public async Task RefreshAsync()
    {
        var ticket = ++_ticket;
        try
        {
            var info = await _shell.Client.GetAssistantAsync();
            var talk = await _shell.Client.GetAssistantConversationAsync(_id);
            if (ticket != _ticket) return;
            SetInfo(info);
            if (_opened)
                foreach (var turn in talk.Turns.Where(t => !AssistantTurn.Waits(t.State))) _went.Add(turn.Id);
            _opened = false;
            Apply(talk);
        }
        catch (HostApiException) { }
    }

    /// <summary>«assistant.changed»: this conversation moved, or any may have.</summary>
    public void OnChanged(string? conversation)
    {
        if (!_open || conversation is { Length: > 0 } && conversation != _id.ToString("D")) return;
        _ = RefreshAsync();
    }

    /// <summary>The model in use, or that there is one, changes what the panel says at its foot.</summary>
    public void OnModelsChanged()
    {
        if (_open) _ = RefreshAsync();
    }

    /// <summary>The Host answers again: a new one knows neither the panel nor the conversation.</summary>
    public void OnHostBack()
    {
        if (!_open) return;
        _ = TellAsync();
        _ = RefreshAsync();
    }

    public Guid ConversationId => _id;

    /// <summary>Shows a conversation the Host gave; the off-screen renders give theirs.</summary>
    public void Apply(AssistantConversationDto talk)
    {
        if (talk.Id != _id) return;
        _talk = talk;
        var added = talk.Turns.Count > 0 && Turns.All(t => t.Id != talk.Turns[^1].Id);
        ListSync.Sync(Turns, talk.Turns, t => t.Id, t => t.Id, t => new AssistantTurn(this, t), (row, t) => row.Update(t));
        for (var i = 0; i < Turns.Count; i++) Turns[i].IsLast = i == Turns.Count - 1;
        Raise(nameof(HasTurns));
        RaiseSending();
        _clock.IsEnabled = Turns.LastOrDefault()?.IsWaiting == true;
        if (added) QuestionAdded?.Invoke();
        foreach (var turn in talk.Turns)
            if (turn is { Go: { } place, State: AssistantTurnState.Done } && _went.Add(turn.Id)) _ = GoAsync(place);
    }

    /// <summary>Sends what I wrote, or <paramref name="again"/> (an example, «Reintentar»), which leaves what I was writing as it is.</summary>
    public async Task SendAsync(string? again, AssistantTurnDto? turn = null)
    {
        var question = (again ?? _text).Trim();
        var pasted = again is null ? _pastedText : null;
        // D292: the box's images, or «Reintentar»'s, which the Engine still has.
        List<AssistantBoxImage> boxed = again is null ? [.. Images] : [];
        IReadOnlyList<Guid> images = again is null ? [.. boxed.Select(i => i.Dto.Id)] : turn?.Images?.Select(i => i.Id).ToList() ?? [];
        if (question.Length == 0 && pasted is null && images.Count == 0 && turn is not { PastedLines: > 0 } || IsBusy || again is null && !CanSend) return;
        _sending = true;
        SetError(null);
        if (again is null)
        {
            Text = "";
            SetPasted(null);
            ClearImages();
        }
        RaiseSending();
        try
        {
            var ticket = ++_ticket;
            var talk = await _shell.Client.AskAssistantAsync(_id, new AssistantAskRequest(question, ProjectId, PageName, ClipId, Pasted: pasted, PastedOf: turn is { PastedLines: > 0 } ? turn.Id : null,
                Images: images.Count == 0 ? null : images));
            if (ticket == _ticket) Apply(talk);
        }
        catch (HostApiException ex)
        {
            // What I wrote is not lost.
            if (again is null && _text.Length == 0) Text = question;
            if (again is null && _pastedText is null) SetPasted(pasted);
            if (again is null && Images.Count == 0)
            {
                foreach (var image in boxed) Images.Add(image);
                RaiseImages();
            }
            SetError(ex.Error);
        }
        finally
        {
            _sending = false;
            RaiseSending();
        }
    }

    /// <summary>«+»: another conversation; what the last one started goes on by itself.</summary>
    void StartNew()
    {
        var old = _id;
        _id = Guid.NewGuid();
        _went.Clear();
        StopClip();
        SetError(null);
        // The images were the old conversation's, which the Engine forgets.
        ClearImages();
        CloseViewer();
        Apply(new AssistantConversationDto(_id, []));
        FocusRequested?.Invoke();
        _ = ForgetAsync(old);
    }

    async Task ForgetAsync(Guid id)
    {
        try { await _shell.Client.ForgetAssistantConversationAsync(id); }
        catch (HostApiException) { }
        // A template's draft is not the conversation's: it is the first thing of the new one.
        await RefreshAsync();
    }

    async Task ActAsync(Func<CancellationToken, Task<AssistantConversationDto>> call)
    {
        var ticket = ++_ticket;
        SetError(null);
        try
        {
            var talk = await call(CancellationToken.None);
            if (ticket == _ticket) Apply(talk);
        }
        catch (HostApiException ex)
        {
            SetError(ex.Error);
            _ = RefreshAsync();
        }
    }

    public void Run(AssistantCard card, AssistantRunRequest request) => _ = ActAsync(ct => _shell.Client.RunAssistantCardAsync(_id, card.Dto.Id, request, ct));
    /// <summary>«Más» (257 A): other phrases like these.</summary>
    public void More(AssistantCard card) => _ = ActAsync(ct => _shell.Client.MoreOfAssistantCardAsync(_id, card.Dto.Id, ct));
    /// <summary>255 A: at the limit of looks, to go on or to answer with what it has.</summary>
    public void MoreLooks(Guid looks, bool more) => _ = ActAsync(ct => _shell.Client.MoreLooksAsync(_id, looks, more, ct));
    public void Dismiss(AssistantCard card) => _ = ActAsync(ct => _shell.Client.DismissAssistantCardAsync(_id, card.Dto.Id, ct));
    public void Undo(Guid step) => _ = ActAsync(ct => _shell.Client.UndoAssistantStepAsync(_id, step, ct));
    public void Stop(Guid step) => _ = ActAsync(ct => _shell.Client.StopAssistantStepAsync(_id, step, ct));

    // ------------------------------------------------------------------ a template's draft (M6.1)

    /// <summary>The text pasted with a question, to read it again.</summary>
    public async Task<string> PastedOfAsync(Guid turn) => (await _shell.Client.GetAssistantPastedAsync(_id, turn)).Text;

    /// <summary>A change of the draft; why it could not be made, for its row to say it.</summary>
    async Task<ApiErrorDto?> QuietlyAsync(Func<Task<AssistantConversationDto>> call)
    {
        var ticket = ++_ticket;
        try
        {
            var talk = await call();
            // Something newer was asked for meanwhile, perhaps read before this change: read again, after it.
            if (ticket == _ticket) Apply(talk);
            else await RefreshAsync();
            return null;
        }
        catch (HostApiException ex) { return ex.Error; }
    }

    public void ShowError(ApiErrorDto error) => SetError(error);
    public Task<ApiErrorDto?> RenameDraftAsync(Guid draft, string name) => QuietlyAsync(() => _shell.Client.RenameDraftAsync(_id, draft, name));
    public Task<ApiErrorDto?> ChangeDraftAsync(Guid draft, string category, AssistantDraftCategoryRequest request) => QuietlyAsync(() => _shell.Client.ChangeDraftCategoryAsync(_id, draft, category, request));
    public void WriteDraft(Guid draft, string? category, string? words) => _ = ActAsync(ct => _shell.Client.WriteDraftAsync(_id, draft, new AssistantDraftWriteRequest(category, words), ct));
    public void StopDraft(Guid draft) => _ = ActAsync(ct => _shell.Client.StopDraftAsync(_id, draft, ct));
    public void CreateFromDraft(Guid draft) => _ = ActAsync(ct => _shell.Client.CreateFromDraftAsync(_id, draft, ct));
    public void DiscardDraft(Guid draft) => _ = ActAsync(ct => _shell.Client.DiscardDraftAsync(_id, draft, ct));

    // ------------------------------------------------------------------ a template's requests to wikis (M6.2, D272, D273)

    public void GoWeb(Guid web) => _ = ActAsync(ct => _shell.Client.GoWebAsync(_id, web, ct));
    public void SkipWeb(Guid web) => _ = ActAsync(ct => _shell.Client.SkipWebAsync(_id, web, ct));
    public void StopWeb(Guid web) => _ = ActAsync(ct => _shell.Client.StopWebAsync(_id, web, ct));
    public void WidenWeb(Guid web, bool widen) => _ = ActAsync(ct => _shell.Client.WidenWebAsync(_id, web, widen, ct));
    public void MoreWeb(Guid web, bool more) => _ = ActAsync(ct => _shell.Client.MoreWebAsync(_id, web, more, ct));

    /// <summary>«Abrir en el navegador»: a page's https address only.</summary>
    public void OpenPage(string? address)
    {
        if (Uri.TryCreate(address, UriKind.Absolute, out var page)) _shell.Dialogs.OpenWebPage(page);
    }

    bool _pasteHint;
    /// <summary>«Pegar el texto»: the box, ready for the page's text, with a line that says so until something is written or pasted.</summary>
    public void PasteHere()
    {
        _pasteHint = true;
        Raise(nameof(ShowPasteHint));
        FocusRequested?.Invoke();
    }
    public bool ShowPasteHint => _pasteHint && _pastedText is null;
    public string PasteHint => Loc.Text("Assistant.Web.Paste.Hint");

    // ------------------------------------------------------------------ the permission (198)

    public IReadOnlyList<AssistantMode> Modes => _info is not { } info ? [] : new[] { AssistantModes.Off, AssistantModes.Ask, AssistantModes.Auto }.Select(m => new AssistantMode(this, info, m)).ToList();
    /// <summary>M6.2 (D272): the internet's own three modes, below the actions'.</summary>
    public IReadOnlyList<AssistantMode> InternetModes => _info is not { } info ? [] : new[] { AssistantModes.Off, AssistantModes.Ask, AssistantModes.Auto }.Select(m => new AssistantMode(this, info, m, internet: true)).ToList();
    /// <summary>While the internet's «Revisión automática» is on, beside the actions' mode in the box.</summary>
    public bool ShowInternetChip => _info?.Internet == AssistantModes.Auto;
    public string ModeText => Loc.Text("Assistant.Mode." + (_info?.Mode ?? AssistantModes.Ask));
    public Geometry ModeIcon => AssistantMode.IconOf(_info?.Mode ?? AssistantModes.Ask);
    public string FootText => _info is not { } info ? ""
        : info.Blocked == "noModels" || info.Model is null ? Loc.Text("Assistant.Model.None")
        : Loc.Format(info.Modes.Contains(AssistantModes.Ask) ? "Assistant.Model" : "Assistant.Model.OnlyAnswers", ("model", info.Model));

    /// <summary>The assistant as the Host last said it, for the off-screen renders.</summary>
    public AssistantDto? Info => _info;

    public bool IsMenuOpen
    {
        get => _menu;
        set => Set(ref _menu, value);
    }

    public void SetInfo(AssistantDto info)
    {
        _info = info;
        foreach (var name in new[] { nameof(Modes), nameof(InternetModes), nameof(ShowInternetChip), nameof(ModeWidth), nameof(ModeText), nameof(ModeIcon), nameof(FootText) }) Raise(name);
        RaiseImages();
    }

    public async Task SetInternetAsync(string mode)
    {
        IsMenuOpen = false;
        try
        {
            SetInfo(await _shell.Client.SetAssistantInternetAsync(mode));
            SetError(null);
        }
        catch (HostApiException ex) { SetError(ex.Error); }
    }

    public async Task SetModeAsync(string mode)
    {
        IsMenuOpen = false;
        try
        {
            SetInfo(await _shell.Client.SetAssistantModeAsync(mode));
            SetError(null);
        }
        catch (HostApiException ex) { SetError(ex.Error); }
    }

    // ------------------------------------------------------------------ the clips of a card (203 A)

    public void Toggle(AssistantHeard heard)
    {
        var stop = ReferenceEquals(_playing, heard);
        StopClip();
        if (stop || heard.Project is not { } project) return;
        SetPlaying(heard);
        if (heard is AssistantClip clip) _player.Play((start, length, token) => AudioSource(project, clip.Id, start, length, token), 0, clip.DurationMs);
        else if (heard is AssistantPhrase phrase) _ = PlayPhraseAsync(project, phrase);
    }

    /// <summary>257 A: a phrase is montaged whole, and plays if nothing else was asked for meanwhile.</summary>
    async Task PlayPhraseAsync(Guid project, AssistantPhrase phrase)
    {
        try
        {
            var pcm = await PhraseSource(project, phrase.Montage);
            if (ReferenceEquals(_playing, phrase)) ComposedAudio.Play(_player, pcm);
        }
        catch (HostApiException ex)
        {
            if (!ReferenceEquals(_playing, phrase)) return;
            SetPlaying(null);
            SetError(ex.Error);
        }
    }

    public void StopClip()
    {
        _player.Stop();
        SetPlaying(null);
    }

    void SetPlaying(AssistantHeard? heard)
    {
        var old = _playing;
        _playing = heard;
        old?.RefreshPlaying();
        heard?.RefreshPlaying();
    }

    public bool IsPlaying(AssistantHeard heard) => ReferenceEquals(_playing, heard);

    protected override void OnLanguageChanged()
    {
        if (_talk is { } talk)
        {
            foreach (var turn in Turns) turn.Leave();
            // A card is drawn again whole: a file unmarked on it, or a category's text put right by hand, stays so.
            var open = Turns.SelectMany(t => t.Blocks).OfType<AssistantCard>().Where(c => c.IsOpen).ToDictionary(c => c.Dto.Id);
            Turns.Clear();
            Apply(talk);
            foreach (var card in Turns.SelectMany(t => t.Blocks).OfType<AssistantCard>())
                if (open.TryGetValue(card.Dto.Id, out var before))
                    foreach (var (step, was) in card.Steps.Zip(before.Steps)) step.Keep(was);
        }
        if (_pastedText is { } pasted) SetPasted(pasted);
        CloseViewer();
        base.OnLanguageChanged();
    }
}

/// <summary>A choice of the permission menu, the actions' or the internet's (M6.2); one the model in use was not measured for is off and says so.</summary>
public sealed class AssistantMode(AssistantViewModel owner, AssistantDto info, string mode, bool internet = false)
{
    public static Geometry IconOf(string mode) => mode switch { AssistantModes.Off => Icons.Ban, AssistantModes.Auto => Icons.Shield, _ => Icons.Hand };

    IReadOnlyList<string> Can => internet ? info.InternetModes ?? [] : info.Modes;
    string Key => internet ? "Assistant.Internet." : "Assistant.Mode.";
    public string Id => (internet ? "AssistantInternet-" : "AssistantMode-") + mode;
    public Geometry Icon => IconOf(mode);
    public string Name => Loc.Text(Key + mode);
    public bool IsChosen => (internet ? info.Internet : info.Mode) == mode;
    public bool CanChoose => Can.Contains(mode);
    public string Under => CanChoose ? Loc.Text($"{Key}{mode}.Text")
        : Loc.Format(internet || info.Modes.Contains(AssistantModes.Ask) ? "Assistant.Mode.NotAuto" : "Assistant.Mode.NotAsk", ("model", info.Model));
    public ICommand ChooseCommand { get; } = new RelayCommand(() => _ = internet ? owner.SetInternetAsync(mode) : owner.SetModeAsync(mode),
        () => (internet ? info.InternetModes ?? [] : info.Modes).Contains(mode));
}

/// <summary>A question and its answer.</summary>
public sealed class AssistantTurn : ObservableObject
{
    readonly AssistantViewModel _owner;
    AssistantTurnDto _dto;
    string _seen;
    bool _last;
    long _loadingSince;

    public AssistantTurn(AssistantViewModel owner, AssistantTurnDto dto)
    {
        _owner = owner;
        _dto = dto;
        // I4: an answer in a language Clipper has no catalog for has its buttons and cards in Clipper's language.
        Words = new AssistantWords(Languages.IsSupported(dto.Language) ? dto.Language : Loc.Instance.Language);
        _seen = JsonSerializer.Serialize(dto, HostClient.Json);
        if (dto.State == AssistantTurnState.Loading) _loadingSince = Environment.TickCount64;
        RetryCommand = new RelayCommand(() => _ = _owner.SendAsync(_dto.Question, _dto), () => !_owner.IsBusy);
        Pasted = dto.PastedLines == 0 ? null : new AssistantPasted(owner, Words, dto.PastedLines, () => owner.PastedOfAsync(dto.Id));
        var images = new List<AssistantShownImage>();
        images.AddRange((dto.Images ?? []).Select((image, i) => new AssistantShownImage(owner, Words, image, i + 1, () => images)));
        Images = images;
        SyncBlocks();
    }

    public Guid Id => _dto.Id;
    public string Question => _dto.Question;
    /// <summary>197 A: the text pasted with it.</summary>
    public AssistantPasted? Pasted { get; }
    public bool HasPasted => Pasted is not null;
    /// <summary>251 A: the images asked with it, above the words.</summary>
    public IReadOnlyList<AssistantShownImage> Images { get; }
    public bool HasImages => Images.Count > 0;
    /// <summary>One without a question is Clipper's own: a draft that was waiting (209 A).</summary>
    public bool HasQuestion => _dto.Question.Length > 0 || HasPasted || HasImages;
    /// <summary>D262: everything of the answer, its cards included, is said in the question's language.</summary>
    public AssistantWords Words { get; }
    public ObservableCollection<object> Blocks { get; } = [];
    public ICommand RetryCommand { get; }

    public static bool Waits(AssistantTurnState state) => state is AssistantTurnState.Waiting or AssistantTurnState.Loading or AssistantTurnState.Answering or AssistantTurnState.Listing or AssistantTurnState.Writing;
    public bool IsWaiting => Waits(_dto.State);
    /// <summary>222 A: while it looks or checks, the list has its own «Parar», and the waiting line is not shown.</summary>
    public bool ShowWaiting => IsWaiting && !_dto.Blocks.Any(b => b.Looks is { Ended: false });
    public bool IsCancelled => _dto.State == AssistantTurnState.Cancelled;
    public bool IsFailed => _dto.State == AssistantTurnState.Failed;
    public string WaitingText => _dto.State switch
    {
        // 249: the first image after the model loads waits while it starts again with its image reader.
        AssistantTurnState.Loading => Words.Format(HasImages ? "Assistant.State.Loading.Images" : "Assistant.State.Loading", ("seconds", Words.Whole(_loadingSince == 0 ? 0 : (Environment.TickCount64 - _loadingSince) / 1000))),
        AssistantTurnState.Waiting => Words["Assistant.State.Waiting"],
        AssistantTurnState.Writing => Words["Assistant.State.Writing"],
        AssistantTurnState.Listing => Words["Assistant.State.Listing"],
        _ => Words["Assistant.State.Answering"],
    };
    public bool ShowWaitingNote => HasImages && _dto.State == AssistantTurnState.Loading;
    public string WaitingNote => Words["Assistant.State.Loading.Images.Note"];
    /// <summary>206: one being written is stopped, and what it had written stays.</summary>
    public string CancelText => Words[_dto.State == AssistantTurnState.Writing ? "Assistant.State.Stop" : "Assistant.Cancel"];
    public string CancelledText => Words[_dto.Blocks.Any(b => b.Lines is not null) ? "Assistant.State.Stopped" : _dto.Blocks.Any(b => b.Looks is not null) ? "Assistant.Looks.Stopped" : "Assistant.State.Cancelled"];
    public string FailedText => Words[Loc.Has("Assistant.Failed." + _dto.ErrorReason) ? "Assistant.Failed." + _dto.ErrorReason : "Assistant.Failed.other"];
    public bool ShowGoModels => IsFailed && _dto.ErrorReason == "load";
    public bool ShowRetry => IsFailed && _last && _dto.ErrorReason != "project";

    public bool IsLast
    {
        get => _last;
        set { if (Set(ref _last, value)) Raise(nameof(ShowRetry)); }
    }

    public void Tick()
    {
        if (IsWaiting) Raise(nameof(WaitingText));
    }

    public void Update(AssistantTurnDto dto)
    {
        var seen = JsonSerializer.Serialize(dto, HostClient.Json);
        if (seen == _seen) return;
        _seen = seen;
        if (dto.State == AssistantTurnState.Loading && _dto.State != AssistantTurnState.Loading) _loadingSince = Environment.TickCount64;
        _dto = dto;
        SyncBlocks();
        Raise(string.Empty);
    }

    public void RefreshCards()
    {
        foreach (var card in Blocks.OfType<AssistantCard>()) card.Refresh();
    }

    /// <summary>What an answer shows grows, and what is already there changes in its place: a card, so a press on it is never lost; the words while they are written; and the guide's
    /// sections, so one that is unfolded stays so.</summary>
    void SyncBlocks()
    {
        for (var i = 0; i < _dto.Blocks.Count; i++)
        {
            var block = _dto.Blocks[i];
            if (i < Blocks.Count)
            {
                if (block.Card is { } same && Blocks[i] is AssistantCard shown && shown.Dto.Id == same.Id) shown.Update(same);
                else if (block.Lines is { } lines && Blocks[i] is AssistantLines written) written.Update(lines);
                else if (block.Draft is { } now && Blocks[i] is AssistantDraft draft && draft.Id == now.Id) draft.Update(now);
                else if (block.Web is { } going && Blocks[i] is AssistantWeb web && web.Id == going.Id) web.Update(going);
                else if (block.Looks is { } looking && Blocks[i] is AssistantLooks looks) looks.Update(looking);
                else if (block.Paste && Blocks[i] is AssistantPaste || block.Sources is not null && Blocks[i] is AssistantSources) continue;
                else if (block.Code is not null && Blocks[i] is AssistantCode || block is { Search: not null, Paste: false } && Blocks[i] is AssistantSearch) continue;
                else if (block.Guide is { } guide && Blocks[i] is AssistantGuide open && open.IsSame(guide)) continue;
                else if (block.Figures is not null && Blocks[i] is AssistantFigures || block.Link is not null && Blocks[i] is AssistantLink) continue;
                else
                {
                    (Blocks[i] as AssistantDraft)?.Leave();
                    Blocks[i] = Block(block);
                }
            }
            else Blocks.Add(Block(block));
        }
        while (Blocks.Count > _dto.Blocks.Count)
        {
            (Blocks[^1] as AssistantDraft)?.Leave();
            Blocks.RemoveAt(Blocks.Count - 1);
        }
    }

    /// <summary>The answer is drawn again: what was being typed in its draft is saved.</summary>
    public void Leave()
    {
        foreach (var draft in Blocks.OfType<AssistantDraft>()) draft.Leave();
    }

    object Block(AssistantBlockDto block)
    {
        if (block.NoModel) return new AssistantNoModel(Words, _owner.ModelsCommand);
        if (block.Lines is { } lines) return new AssistantLines(_owner, lines);
        if (block.Guide is { } guide) return new AssistantGuide(_owner, Words, guide);
        if (block.Note is { } note) return new AssistantNote(Words.Plain(note));
        if (block.Text is { } text) return new AssistantSaid(Words.Say(text));
        if (block.Figures is { } figures) return new AssistantFigures(_owner, Words, figures);
        if (block.Link is { } link) return new AssistantLink(_owner, Words, link);
        if (block.Card is { } card) return new AssistantCard(_owner, Words, card);
        if (block.Draft is { } draft) return new AssistantDraft(_owner, Words, draft);
        if (block.Web is { } web) return new AssistantWeb(_owner, Words, web);
        if (block.Looks is { } looks) return new AssistantLooks(_owner, Words, looks, _dto.ProjectId is not null, HasImages);
        if (block.Paste) return new AssistantPaste(_owner, Words, block.Open, block.Search);
        if (block.Sources is { Count: > 0 } sources) return new AssistantSources(_owner, Words, sources);
        if (block.Code is { } code) return new AssistantCode(_owner, Words, code);
        if (block.Search is { } search) return new AssistantSearch(_owner, Words, search);
        return new AssistantSaid([]);
    }
}

/// <summary>A sentence of Clipper's.</summary>
public sealed record AssistantSaid(IReadOnlyList<TextPiece> Pieces);

/// <summary>A small note of Clipper's about the answer: something was left out of it (206).</summary>
public sealed record AssistantNote(string Text);

/// <summary>A line of the guide or of the model's words (M7.1).</summary>
public sealed class AssistantLine(AssistantViewModel owner, AssistantLineDto dto)
{
    public AssistantLineDto Dto => dto;
    public IReadOnlyList<TextPiece> Pieces { get; } = AssistantWords.Of(dto, owner.OpenPage);
    public string Mark => dto.Kind == AssistantLineKinds.Step ? dto.Mark + "." : "•";
    public bool HasMark => dto.Kind is AssistantLineKinds.Step or AssistantLineKinds.Item;
    public bool IsHead => dto.Kind == AssistantLineKinds.Head;
    public bool IsCode => dto.Kind == AssistantLineKinds.Code;
    public Thickness Margin { get; } = new(dto.Level * 22, 0, 0, 0);
}

/// <summary>The model's words, which grow while they are written: a line that has not changed is not drawn again.</summary>
public sealed class AssistantLines
{
    readonly AssistantViewModel _owner;

    public AssistantLines(AssistantViewModel owner, IReadOnlyList<AssistantLineDto> lines)
    {
        _owner = owner;
        Update(lines);
    }

    public ObservableCollection<AssistantLine> Lines { get; } = [];

    static bool Same(AssistantLineDto a, AssistantLineDto b) => a.Kind == b.Kind && a.Mark == b.Mark && a.Level == b.Level && a.Spans.SequenceEqual(b.Spans);

    public void Update(IReadOnlyList<AssistantLineDto> lines)
    {
        for (var i = 0; i < lines.Count; i++)
        {
            if (i >= Lines.Count) Lines.Add(new AssistantLine(_owner, lines[i]));
            else if (!Same(Lines[i].Dto, lines[i])) Lines[i] = new AssistantLine(_owner, lines[i]);
        }
        while (Lines.Count > lines.Count) Lines.RemoveAt(Lines.Count - 1);
    }
}

/// <summary>199, 206: the guide's sections the search found, on a card, or the ones the answer used, under it.</summary>
public sealed class AssistantGuide(AssistantViewModel owner, AssistantWords words, AssistantGuideDto dto)
{
    public AssistantWords Words => words;
    public bool Found => dto.Found;
    public IReadOnlyList<AssistantSection> Links { get; } = dto.Links.Select(l => new AssistantSection(owner, words, l)).ToList();
    public bool IsSame(AssistantGuideDto other) => other.Found == dto.Found && other.Links.SequenceEqual(dto.Links);
}

/// <summary>205 B: a section of the guide unfolds where its link is, and folds again.</summary>
public sealed class AssistantSection : ObservableObject
{
    readonly AssistantViewModel _owner;
    readonly AssistantWords _words;
    readonly AssistantGuideLinkDto _dto;
    bool _open, _failed;

    public AssistantSection(AssistantViewModel owner, AssistantWords words, AssistantGuideLinkDto dto)
    {
        (_owner, _words, _dto) = (owner, words, dto);
        ToggleCommand = new RelayCommand(() => IsOpen = !IsOpen);
    }

    public string Text => _dto.Heading.Length == 0 ? _dto.Page : $"{_dto.Page} › {_dto.Heading}";
    public ICommand ToggleCommand { get; }
    public ObservableCollection<AssistantLine> Lines { get; } = [];
    public bool HasLines => _open && Lines.Count > 0;
    public string FailedText => _open && _failed ? _words["Assistant.Guide.Failed"] : "";
    public Geometry Icon => _open ? Icons.ChevronDown : Icons.ChevronRight;

    public bool IsOpen
    {
        get => _open;
        set
        {
            if (!Set(ref _open, value)) return;
            if (value) _owner.OnSectionOpened();
            RaiseAll();
            if (value && Lines.Count == 0) _ = ReadAsync();
        }
    }

    async Task ReadAsync()
    {
        try
        {
            _failed = false;
            var section = await _owner.SectionAsync(_dto.Id, _words.Language);
            if (Lines.Count == 0) foreach (var line in section.Lines) Lines.Add(new AssistantLine(_owner, line));
        }
        catch (HostApiException) { _failed = true; }
        RaiseAll();
    }

    void RaiseAll()
    {
        foreach (var name in new[] { nameof(HasLines), nameof(FailedText), nameof(Icon) }) Raise(name);
    }
}

/// <summary>199: there is no language model yet.</summary>
public sealed record AssistantNoModel(AssistantWords Words, ICommand GoCommand);

/// <summary>A place of Clipper to open.</summary>
public sealed class AssistantLink(AssistantViewModel owner, AssistantWords words, AssistantLinkDto dto)
{
    public string Text { get; } = words.Plain(dto.Text);
    public AssistantPlaceDto Place => dto.Place;
    public ICommand GoCommand { get; } = new RelayCommand(() => _ = owner.GoAsync(dto.Place));
}

public sealed record AssistantFigure(string Name, string Value, bool Empty);

/// <summary>The figures, only Clipper's (D255).</summary>
public sealed class AssistantFigures(AssistantViewModel owner, AssistantWords words, AssistantFiguresDto dto)
{
    static AssistantFigure Of(AssistantWords words, AssistantFigureDto f, bool cell) => new(words.Plain(f.Name), cell && f.Empty ? "—" : words.Plain(f.Value), f.Empty);

    public AssistantWords Words => words;
    public string Heading { get; } = dto.Heading is { } heading ? words.Plain(heading) : "";
    public IReadOnlyList<AssistantFigure> Cells { get; } = dto.Cells.Select(c => Of(words, c, cell: true)).ToList();
    public IReadOnlyList<AssistantFigure> Rows { get; } = dto.Rows.Select(r => Of(words, r, cell: false)).ToList();
    public IReadOnlyList<AssistantLink> Links { get; } = dto.Links.Select(l => new AssistantLink(owner, words, l)).ToList();
    public bool HasCells => Cells.Count > 0;
    public bool HasRows => Rows.Count > 0;
    public bool HasLinks => Links.Count > 0;
}

/// <summary>M7.4 (215 A): a file on a card, with its mark, its name and why it is there.</summary>
public sealed class AssistantFile(AssistantCard card, AssistantFileDto dto, bool alone) : ObservableObject
{
    bool _marked = true;

    public Guid Id => dto.Id;
    public string Name => dto.Name;
    AssistantTextDto _note = dto.Note;
    public IReadOnlyList<TextPiece> Note => card.Words.Say(_note);
    /// <summary>M9.6: how long it is.</summary>
    public string Length { get; } = dto.DurationMs is { } ms ? card.Words.Span(Math.Round(ms / 1000.0)) : "";
    /// <summary>D298: its whole name and words, when it is pointed at.</summary>
    public string Full => dto.Name + "\n" + card.Words.Plain(_note);
    /// <summary>D298: on a card that deletes, what stays of a file and what is lost is never cut.</summary>
    public bool Wraps => card.Deletes;
    public bool HasMark => !alone;

    public bool IsMarked
    {
        get => _marked;
        set { if (Set(ref _marked, value)) card.OnMarks(); }
    }

    /// <summary>What becomes of it with the files left marked now.</summary>
    public void Say(AssistantTextDto note)
    {
        if (_note == note) return;
        _note = note;
        Raise(nameof(Note));
        Raise(nameof(Full));
    }
}

/// <summary>An action on a card: what it would do, and then what it did.</summary>
public sealed class AssistantStep : ObservableObject
{
    readonly AssistantViewModel _owner;
    readonly AssistantCard _card;
    AssistantStepDto _dto;
    // M9.6: the step as it reads with the files left marked.
    AssistantStepDto _said;
    bool _marked = true;

    public AssistantStep(AssistantViewModel owner, AssistantCard card, AssistantStepDto dto)
    {
        (_owner, _card, _dto, _said) = (owner, card, dto, dto);
        Clips = dto.Clips?.Select(c => new AssistantClip(owner, card, c, dto.Clips.Count == 1)).ToList() ?? [];
        var voice = dto.Title.Values?.GetValueOrDefault("name")?.Text;
        Phrases = dto.Phrases?.Select(p => new AssistantPhrase(owner, card, p, voice, dto.Phrases.Count == 1)).ToList() ?? [];
        Rows = dto.Rows?.Select(r => new AssistantRow(card.Words, r)).ToList() ?? [];
        Box = dto.Words is { } words ? new AssistantWordsBox(card, words) : null;
        Files = dto.Files?.Select(f => new AssistantFile(card, f, dto.Files.Count == 1)).ToList() ?? [];
        UndoCommand = new RelayCommand(() => _owner.Undo(_dto.Id));
        StopCommand = new RelayCommand(() => _owner.Stop(_dto.Id));
        GoCommand = new RelayCommand(() => { if (_dto.Link is { } link) _ = _owner.GoAsync(link.Place); });
    }

    public AssistantStepDto Dto => _dto;
    public AssistantWords Words => _card.Words;
    public Guid Id => _dto.Id;
    public IReadOnlyList<AssistantClip> Clips { get; }
    public bool ShowClips => IsWaiting && Clips.Count > 0;
    /// <summary>257 A, 258 and 256 C.</summary>
    public IReadOnlyList<AssistantPhrase> Phrases { get; }
    public bool ShowPhrases => IsWaiting && Phrases.Count > 0;
    public IReadOnlyList<AssistantRow> Rows { get; }
    public bool ShowRows => IsWaiting && Rows.Count > 0;
    public AssistantWordsBox? Box { get; }
    public bool ShowBox => IsWaiting && Box is not null;
    /// <summary>What is heard on it, clips or phrases.</summary>
    public IEnumerable<AssistantHeard> Heard => Clips.Concat<AssistantHeard>(Phrases);
    /// <summary>One whose clips, phrases or files are all left out, or whose text says nothing, is not done.</summary>
    public bool HasWork => (!Heard.Any() || Heard.Any(h => h.IsMarked)) && (Files.Count == 0 || Files.Any(f => f.IsMarked)) && Box is not { IsEmpty: true };
    /// <summary>The mark of its card by what it does; a hand for the rest, since it waits for mine.</summary>
    public Geometry Icon => _dto.Action switch
    {
        "projects.copy" => Icons.Copy,
        "profiles.create" or "profiles.change" => Icons.Export,
        "settings.library" => Icons.Folder,
        "templates.define" => Icons.Pencil,
        "templates.add_category" => Icons.Plus,
        "composer.phrase" or "composer.save" => Icons.Grid,
        _ => Icons.Hand,
    };
    public string OtherText => _dto.Other is { } other ? Words.Plain(other) : "";
    public bool HasOther => _dto.Other is not null;
    public IReadOnlyList<AssistantFile> Files { get; }
    public bool ShowFiles => IsWaiting && Files.Count > 0;
    /// <summary>«3 de 3 marcados», over a list of files.</summary>
    public string FilesMarked => Words.Format("Assistant.Card.Marked", ("marked", Files.Count(f => f.IsMarked)), ("total", Files.Count));
    public bool ShowFilesMarked => ShowFiles && Files.Count > 1;
    public ICommand UndoCommand { get; }
    public ICommand StopCommand { get; }
    public ICommand GoCommand { get; }

    static bool IsNote(AssistantTextDto text) => text.Key.StartsWith("Assistant.Can.", StringComparison.Ordinal);

    public IReadOnlyList<TextPiece> Title => Words.Say(_said.Title);
    public string PlainTitle => Words.Plain(_dto.Title);
    /// <summary>What changes, and whether it can be taken back, which goes apart under it on a card of its own.</summary>
    public IReadOnlyList<TextPiece> Details => Words.Say(_said.Details.Where(d => !IsNote(d)));
    public bool HasDetails => _dto.Details.Any(d => !IsNote(d));
    public IReadOnlyList<TextPiece> Notes => Words.Say(_said.Details.Where(IsNote));
    public bool HasNotes => _dto.Details.Any(IsNote);
    public IReadOnlyList<TextPiece> AllDetails => Words.Say(_said.Details);
    public string Button => Words.Plain(_dto.Button);
    /// <summary>The button with how many clips, phrases or files are left marked, when it lists several.</summary>
    public string ButtonText
    {
        get
        {
            var (all, marked) = Files.Count > 0 ? (Files.Count, Files.Count(f => f.IsMarked)) : (Heard.Count(), Heard.Count(h => h.IsMarked));
            return all <= 1 ? Button : Loc.Has(_dto.Button.Key + ".Marked.Other") ? Words.Plural(_dto.Button.Key + ".Marked", marked) : Button + " " + Words.Whole(marked);
        }
    }

    public bool IsWaiting => _dto.State == AssistantStepState.Waiting;
    public bool IsRunning => _dto.State == AssistantStepState.Running;
    public bool IsDone => _dto.State == AssistantStepState.Done;
    public bool IsFailed => _dto.State == AssistantStepState.Failed;
    public bool ShowMark => !IsWaiting && !IsRunning;
    public Geometry MarkIcon => _dto.State switch
    {
        AssistantStepState.Done => Icons.Check,
        AssistantStepState.Failed or AssistantStepState.Changed => Icons.Alert,
        AssistantStepState.Undone => Icons.Undo,
        _ => Icons.Close,
    };
    public Brush MarkBrush => VoiceText.BrushOf(_dto.State switch
    {
        AssistantStepState.Done => "Clipper.Active",
        AssistantStepState.Failed => "Clipper.Error",
        AssistantStepState.Changed => "Clipper.Warning",
        _ => "Clipper.Muted",
    });

    public bool HasPercent => IsRunning && _dto.Percent is not null;
    public double Percent => _dto.Percent ?? 0;
    public string Progress => IsRunning && _dto.Progress is { } progress ? Words.Plain(progress) : "";
    /// <summary>What became of a step that is not simply done.</summary>
    public string Outcome => _dto.State switch
    {
        AssistantStepState.Undone => Words["Assistant.Card.Undone"],
        AssistantStepState.Skipped => Words["Assistant.Card.Skipped"],
        _ => "",
    };
    public string Warning => _dto.State == AssistantStepState.Changed ? Words["Assistant.Card.Changed.Text"] : _dto.Note is { } note ? Words.Plain(note) : "";
    public string Error => IsFailed ? Words.Error(_dto.Error ?? "", _dto.ErrorArgs) : "";
    public string ChangedText => $"{PlainTitle}. {Words["Assistant.Card.Changed.Text"]}";
    public string DismissedText => $"{PlainTitle}. {Words["Assistant.Card.Dismissed"]}";

    public bool CanUndo => _dto.CanUndo;
    public bool CanStop => !_dto.CanUndo && _dto.CanStop;
    public bool HasLink => IsDone && !_dto.CanUndo && !_dto.CanStop && _dto.Link is not null;
    public string LinkText => _dto.Link is { } link ? Words.Plain(link.Text) : "";

    public bool IsMarked
    {
        get => _marked;
        set { if (Set(ref _marked, value)) _card.OnMarks(); }
    }

    public void Update(AssistantStepDto dto)
    {
        _dto = dto;
        Follow();
        Raise(string.Empty);
    }

    /// <summary>What was marked and written on the same step, drawn before in another language.</summary>
    internal void Keep(AssistantStep before)
    {
        IsMarked = before.IsMarked;
        foreach (var heard in Heard)
            if (before.Heard.FirstOrDefault(h => h.Id == heard.Id) is { } same) heard.IsMarked = same.IsMarked;
        foreach (var file in Files)
            if (before.Files.FirstOrDefault(f => f.Id == file.Id) is { } same) file.IsMarked = same.IsMarked;
        if (Box is { } box && before.Box is { } written) (box.Definition, box.Examples, box.Exclude) = (written.Definition, written.Examples, written.Exclude);
    }

    /// <summary>M9.6: what the card says is of the files or clips left marked, while it waits.</summary>
    void Follow()
    {
        _said = !IsWaiting ? _dto : Clips.Count > 0 ? AssistantTotals.Of(_dto, Clips.Where(c => c.IsMarked).Select(c => c.Id).ToHashSet())
            : AssistantTotals.Of(_dto, Files.Where(f => f.IsMarked).Select(f => f.Id).ToHashSet());
        foreach (var (file, now) in Files.Zip(_said.Files ?? [])) file.Say(now.Note);
    }

    internal void RaiseMarks()
    {
        Raise(nameof(FilesMarked));
        if (Files.Count == 0 && Clips.Count == 0) return;
        Follow();
        foreach (var name in new[] { nameof(Title), nameof(PlainTitle), nameof(Details), nameof(Notes), nameof(AllDetails) }) Raise(name);
    }
}

/// <summary>A card (196 B, 203 A, 204): one action, a plan of several with a mark for each, or a deletion, always alone.</summary>
public sealed class AssistantCard : ObservableObject
{
    readonly AssistantViewModel _owner;

    public AssistantCard(AssistantViewModel owner, AssistantWords words, AssistantCardDto dto)
    {
        (_owner, Words, Dto) = (owner, words, dto);
        Steps = dto.Steps.Select(s => new AssistantStep(owner, this, s)).ToList();
        RunCommand = new RelayCommand(() => _owner.Run(this, Request()), () => CanRun);
        OtherCommand = new RelayCommand(() => _owner.Run(this, Request() with { Other = true }), () => CanRun);
        MoreCommand = new RelayCommand(() => _owner.More(this), () => Dto.Open && !IsElsewhere);
        DismissCommand = new RelayCommand(() => _owner.Dismiss(this));
    }

    public AssistantCardDto Dto { get; private set; }
    public AssistantWords Words { get; }
    public IReadOnlyList<AssistantStep> Steps { get; }
    public AssistantStep First => Steps[0];
    public ICommand RunCommand { get; }
    /// <summary>258: the card's second button, which does it another way.</summary>
    public ICommand OtherCommand { get; }
    /// <summary>257 A: «Más».</summary>
    public ICommand MoreCommand { get; }
    public ICommand DismissCommand { get; }

    bool Single => Steps.Count == 1;
    public bool Deletes => Dto.Deletes;
    public bool IsOpen => Dto.Open;
    public bool IsPlan => !Single;
    /// <summary>One action waiting for its button.</summary>
    public bool ShowAsk => Single && Dto.Open && !Dto.Deletes;
    public bool ShowDelete => Single && Dto.Open && Dto.Deletes;
    public bool ShowSingle => Single && Dto.Open;
    /// <summary>204: what a single action leaves in its card's place.</summary>
    public bool ShowResult => Single && !Dto.Open && First.Dto.State is not (AssistantStepState.Changed or AssistantStepState.Skipped);
    public bool ShowChanged => Single && !Dto.Open && First.Dto.State == AssistantStepState.Changed;
    public bool ShowDismissed => Single && !Dto.Open && First.Dto.State == AssistantStepState.Skipped;
    /// <summary>The work goes on without the panel, in its own banner.</summary>
    public bool ShowBanner => !Dto.Open && Steps.Any(s => s is { IsRunning: true, Dto.CanStop: true });

    public string PlanTitle => Dto.Open ? Words.Plural("Assistant.Card.Steps", Steps.Count)
        : Words.Format("Assistant.Card.StepsDone", ("done", Steps.Count(s => s.Dto.State is AssistantStepState.Done or AssistantStepState.Undone)), ("total", Steps.Count));

    /// <summary>The steps left marked, each with something to do.</summary>
    IReadOnlyList<AssistantStep> Marked => Steps.Where(s => (Single || s.IsMarked) && s.HasWork).ToList();

    public string RunText
    {
        get
        {
            var marked = Marked;
            if (Single) return First.ButtonText;
            return marked.Count > 1 ? Words.Format("Assistant.Card.DoAll", ("count", marked.Count)) : Words["Assistant.Card.Do"];
        }
    }

    /// <summary>A card is used in the project it was made for.</summary>
    public bool IsElsewhere => Dto.Open && Dto.ProjectId is { } project && project != _owner.ProjectId;
    public bool CanRun => Dto.Open && !IsElsewhere && Marked.Count > 0;

    /// <summary>Each step with its own clips left: the same clip can be on two of them.</summary>
    AssistantRunRequest Request() => new(Marked.Select(s => new AssistantMarkDto(s.Id, !s.Heard.Any() ? null : s.Heard.Where(h => h.IsMarked).Select(h => h.Id).ToList(),
        s.Files.Count == 0 ? null : s.Files.Where(f => f.IsMarked).Select(f => f.Id).ToList(), s.Box?.Text)).ToList());

    public void OnMarks()
    {
        Raise(nameof(RunText));
        foreach (var step in Steps) step.RaiseMarks();
        CommandManager.InvalidateRequerySuggested();
    }

    public void Refresh()
    {
        Raise(nameof(IsElsewhere));
        CommandManager.InvalidateRequerySuggested();
    }

    public void Update(AssistantCardDto dto)
    {
        Dto = dto;
        foreach (var (step, now) in Steps.Zip(dto.Steps)) step.Update(now);
        if (!dto.Open && Steps.SelectMany(s => s.Heard).Any(_owner.IsPlaying)) _owner.StopClip();
        Raise(string.Empty);
        CommandManager.InvalidateRequerySuggested();
    }
}
