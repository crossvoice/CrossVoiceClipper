using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>197 A: a longer text pasted, apart from the question, with its lines counted; «Ver» unfolds it. In the box it can be taken out.</summary>
public sealed class AssistantPasted : ObservableObject
{
    readonly AssistantViewModel _owner;
    readonly AssistantWords _words;
    readonly Func<Task<string>> _read;
    readonly int _lines;
    string _text = "";
    bool _open;

    public AssistantPasted(AssistantViewModel owner, AssistantWords words, int lines, Func<Task<string>> read, Action? remove = null)
    {
        (_owner, _words, _lines, _read) = (owner, words, lines, read);
        ToggleCommand = new RelayCommand(() => _ = ToggleAsync());
        RemoveCommand = new RelayCommand(() => remove?.Invoke());
        CanRemove = remove is not null;
    }

    public string Title => _words.Plural("Assistant.Pasted", _lines);
    public string ToggleText => _words[_open ? "Assistant.Pasted.Hide" : "Assistant.Pasted.Show"];
    public string RemoveText => _words["Assistant.Pasted.Remove"];
    public string Text => _text;
    public bool IsOpen => _open;
    public bool CanRemove { get; }
    public ICommand ToggleCommand { get; }
    public ICommand RemoveCommand { get; }

    async Task ToggleAsync()
    {
        if (!_open)
        {
            _owner.OnSectionOpened();
            try { _text = await _read(); }
            catch (HostApiException) { return; }
        }
        _open = !_open;
        Raise(string.Empty);
    }
}

/// <summary>M6.1 (D255, D267): a template's draft in the conversation. 197 A: a row for each category, with its mark; 207: the rows fill one by one while the model
/// writes them; 208 A: a row unfolds where it is; 210: what is worth a look, and what is left to write. It is a template only with «Crear plantilla».</summary>
public sealed class AssistantDraft : ObservableObject
{
    readonly AssistantViewModel _owner;
    string? _typed;
    string _nameError = "";

    public AssistantDraft(AssistantViewModel owner, AssistantWords words, AssistantDraftDto dto)
    {
        (_owner, Words, Dto) = (owner, words, dto);
        RenameCommand = new RelayCommand(() => { _typed = Dto.Name; RaiseName(); });
        SaveNameCommand = new RelayCommand(() => _ = SaveNameAsync());
        CancelNameCommand = new RelayCommand(() => { (_typed, _nameError) = (null, ""); RaiseName(); });
        StopCommand = new RelayCommand(() => _owner.StopDraft(Dto.Id));
        WriteLeftCommand = new RelayCommand(() => _owner.WriteDraft(Dto.Id, null, null));
        CreateCommand = new RelayCommand(() => _ = CreateAsync(), () => CanCreate);
        DiscardCommand = new RelayCommand(() => _owner.DiscardDraft(Dto.Id));
        Update(dto);
    }

    public AssistantDraftDto Dto { get; private set; }
    public AssistantWords Words { get; }
    public Guid Id => Dto.Id;
    public ObservableCollection<AssistantDraftRow> Rows { get; } = [];
    public ICommand RenameCommand { get; }
    public ICommand SaveNameCommand { get; }
    public ICommand CancelNameCommand { get; }
    public ICommand StopCommand { get; }
    public ICommand WriteLeftCommand { get; }
    public ICommand CreateCommand { get; }
    public ICommand DiscardCommand { get; }

    public string Name => Dto.Name;
    /// <summary>The template's name while it is changed where it is.</summary>
    public bool IsNaming => _typed is not null;
    public string TypedName
    {
        get => _typed ?? Dto.Name;
        set
        {
            if (_typed is null || _typed == value) return;
            (_typed, _nameError) = (value, "");
            Raise(nameof(NameError));
            Raise(nameof(HasNameError));
        }
    }
    public string NameError => _nameError;
    public bool HasNameError => _nameError.Length > 0;

    void RaiseName()
    {
        foreach (var name in new[] { nameof(IsNaming), nameof(TypedName), nameof(NameError), nameof(HasNameError) }) Raise(name);
    }

    async Task SaveNameAsync()
    {
        if (_typed is not { } typed) return;
        if (typed.Trim() != Dto.Name && await _owner.RenameDraftAsync(Dto.Id, typed) is { } error)
        {
            _nameError = Words.Error(error.Code, error.Args);
            RaiseName();
            return;
        }
        (_typed, _nameError) = (null, "");
        RaiseName();
    }

    public string MarkedText
    {
        get
        {
            var looks = Dto.Categories.Count(c => c.Looks.Count > 0);
            return Words.Format("Assistant.Draft.Marked", ("on", Words.Whole(Dto.Categories.Count(c => c.On))), ("total", Words.Whole(Dto.Categories.Count))) + (looks > 0 ? " · " + Words.Plural("Assistant.Draft.Looks", looks) : "");
        }
    }
    public bool IsWriting => Dto.Writing;
    public string WritingText => Words.Format("Assistant.Draft.Writing", ("at", Words.Whole(Math.Min(Dto.Done + 1, Dto.Total))), ("total", Words.Whole(Dto.Total)));
    public double Percent => Dto.Total == 0 ? 0 : 100.0 * Dto.Done / Dto.Total;
    public string ErrorText => Dto.ErrorReason is not { } reason ? "" : Words[Loc.Has("Assistant.Draft.Stopped." + reason) ? "Assistant.Draft.Stopped." + reason : "Assistant.Draft.Stopped.other"];
    public string NotesText => string.Join("\n", Dto.Notes.Select(Words.Plain));
    /// <summary>M6.2 (220): the wiki pages it comes from, with the wiki and its licence; each page opens in the browser.</summary>
    public bool HasPages => Dto.Pages is { Count: > 0 };
    public IReadOnlyList<AssistantDraftPage> Pages => Dto.Pages?.Select(p => new AssistantDraftPage(_owner, p)).ToList() ?? [];
    public string PagesBefore => PagesSentence().Before;
    public string PagesAfter => PagesSentence().After;

    (string Before, string After) PagesSentence()
    {
        if (Dto.Pages is not { Count: > 0 } pages) return ("", "");
        // D283: a page of Steam or the web states no licence.
        var licences = string.Join(", ", pages.Select(p => p.Licence).Where(l => l.Length > 0).Distinct());
        var text = Words.Format(licences.Length > 0 ? "Assistant.Draft.Pages" : "Assistant.Draft.Pages.NoLicence", ("pages", "\u0000"), ("wiki", string.Join(", ", pages.Select(p => p.Wiki).Distinct())),
            ("licence", licences));
        var at = text.IndexOf('\u0000');
        return at < 0 ? (text, "") : (text[..at], text[(at + 1)..]);
    }

    /// <summary>With some still to write, writing them comes before creating the template.</summary>
    public bool ShowWriteLeft => !Dto.Writing && Dto.Left > 0;
    public string WriteLeftText => Words.Plural("Assistant.Draft.WriteLeft", Dto.Left);
    public bool CanCreate => !Dto.Writing && Dto.Ready > 0;
    public string CreateText => CanCreate ? Words.Format("Assistant.Draft.CreateWith", ("count", Words.Whole(Dto.Ready))) : Words["Assistant.Draft.Create"];

    /// <summary>What is still being typed goes in too; a name that cannot be is said where it is, and nothing is created.</summary>
    async Task CreateAsync()
    {
        await SaveNameAsync();
        var saved = !IsNaming;
        foreach (var row in Rows) saved &= await row.FlushAsync();
        if (saved) _owner.CreateFromDraft(Dto.Id);
    }

    public void Fail(ApiErrorDto error) => _owner.ShowError(error);

    public Task<ApiErrorDto?> ChangeAsync(string category, AssistantDraftCategoryRequest request) => _owner.ChangeDraftAsync(Dto.Id, category, request);
    public void Write(string category, string words) => _owner.WriteDraft(Dto.Id, category, words);

    /// <summary>One row is open at a time, and it is read from its start.</summary>
    public void Toggle(AssistantDraftRow row)
    {
        var open = !row.IsOpen;
        if (open) _owner.OnSectionOpened();
        foreach (var other in Rows) other.IsOpen = open && ReferenceEquals(other, row);
    }

    public void Update(AssistantDraftDto dto)
    {
        Dto = dto;
        ListSync.Sync(Rows, dto.Categories, r => r.Id, c => c.Id, c => new AssistantDraftRow(this, c), (row, c) => row.Update(c));
        Raise(string.Empty);
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>The draft is no longer shown here: what was being typed in it is saved.</summary>
    public void Leave()
    {
        foreach (var row in Rows) _ = row.FlushAsync();
    }
}

public sealed class AssistantDraftExample(AssistantDraftRow row, string text) : ObservableObject
{
    string _text = text;
    public string Text
    {
        get => _text;
        set { if (Set(ref _text, value)) row.OnTexts(); }
    }
    public AssistantWords Words => row.Words;
    public ICommand RemoveCommand => new RelayCommand(() => row.Remove(this));
}

public sealed class AssistantDraftSound(AssistantDraftRow row, string group, bool on) : ObservableObject
{
    public string Group => group;
    public string Name => row.Words[CategoryDisplay.SoundKey(group)];
    public bool IsOn
    {
        get => on;
        set
        {
            if (!Set(ref on, value)) return;
            row.OnSounds();
        }
    }
    /// <summary>What the Engine has, without sending it back.</summary>
    public void Show(bool value)
    {
        if (on == value) return;
        on = value;
        Raise(nameof(IsOn));
    }
}

/// <summary>A category of the draft: its line, and unfolded its name, kind, sounds and texts, saved a moment after the last key as in Categorías; what the Engine has of it
/// comes in only where nothing is being typed.</summary>
public sealed class AssistantDraftRow : ObservableObject
{
    readonly AssistantDraft _draft;
    static readonly TimeSpan Soon = TimeSpan.FromMilliseconds(600);
    readonly DispatcherTimer _save;
    AssistantDraftCategoryDto _dto;
    Task<bool> _saving = Task.FromResult(true);
    string _name = "", _definition = "", _exclude = "", _words = "", _error = "";
    bool _open, _on, _named, _texted, _loading;
    /// <summary>Saves going on: until they land, what the Engine tells is older than what is typed.</summary>
    int _saves;

    public AssistantDraftRow(AssistantDraft draft, AssistantDraftCategoryDto dto)
    {
        (_draft, _dto) = (draft, dto);
        _save = new DispatcherTimer { Interval = Soon };
        _save.Tick += (_, _) => _ = FlushAsync();
        foreach (var group in SoundGroups.All) Sounds.Add(new AssistantDraftSound(this, group, dto.SoundGroups.Contains(group)));
        ToggleCommand = new RelayCommand(() => _draft.Toggle(this));
        AddExampleCommand = new RelayCommand(() => { Examples.Add(new AssistantDraftExample(this, "")); OnTexts(); }, () => CanType);
        AgainCommand = new RelayCommand(() => _ = AgainAsync(), () => CanType);
        Update(dto);
    }

    public string Id => _dto.Id;
    public AssistantWords Words => _draft.Words;
    public ObservableCollection<AssistantDraftExample> Examples { get; } = [];
    public ObservableCollection<AssistantDraftSound> Sounds { get; } = [];
    public ICommand ToggleCommand { get; }
    public ICommand AddExampleCommand { get; }
    public ICommand AgainCommand { get; }

    // ------------------------------------------------------------------ its line

    public string Name => _dto.Name;
    public string KindText => _dto.Kind switch { CategoryKinds.Sound => Words["Category.Suffix.Sound"], CategoryKinds.SpeechOrSound => Words["Category.Suffix.SpeechOrSound"], _ => "" };
    public bool IsWriting => _dto.State == AssistantDraftState.Writing;
    bool HasText => _dto.Text.Definition.Length > 0;
    public string Under => IsWriting ? Words["Assistant.Draft.State.Writing"] : HasText ? _dto.Text.Definition : Words[_dto.On && _draft.Dto.Writing ? "Assistant.Draft.State.Waiting" : "Assistant.Draft.State.Left"];
    /// <summary>The whole line, for a screen reader.</summary>
    public string OpenText => Name + KindText + (HasLook ? " · " + Words.Plural("Assistant.Draft.Looks", _dto.Looks.Count) : "") + ". " + Under;
    /// <summary>Without its mark, or with nothing written yet, it is dimmed.</summary>
    public bool IsDim => !_on || !HasText && !IsWriting;
    public bool IsOff => !_on;
    public bool HasLook => _dto.Looks.Count > 0;
    public IReadOnlyList<AssistantSaid> Looks => [.. _dto.Looks.Select(l => new AssistantSaid(Words.Say(l)))];
    public string FromText => _dto.From is { } from ? Words.Plain(from) : "";
    public Geometry FoldIcon => _open ? Icons.ChevronDown : Icons.ChevronRight;

    public bool IsOpen
    {
        get => _open;
        set
        {
            if (!Set(ref _open, value)) return;
            Raise(nameof(FoldIcon));
            Raise(nameof(Editor));
            if (!value) _ = CloseAsync();
        }
    }

    /// <summary>What was typed is saved; a name that cannot be is left as it was.</summary>
    async Task CloseAsync()
    {
        await FlushAsync();
        if (_open || !HasNameError) return;
        _name = _dto.Name;
        SetError("");
        Raise(nameof(EditName));
    }

    public bool IsOn
    {
        get => _on;
        set
        {
            if (!Set(ref _on, value)) return;
            Raise(nameof(IsDim));
            Raise(nameof(IsOff));
            _ = _draft.ChangeAsync(Id, new AssistantDraftCategoryRequest(On: value));
        }
    }

    // ------------------------------------------------------------------ its editor

    /// <summary>The row itself while it is open: its fields are only made then.</summary>
    public AssistantDraftRow? Editor => _open ? this : null;

    public bool CanType => !IsWriting;

    public string EditName
    {
        get => _name;
        set
        {
            if (!Set(ref _name, value) || _loading) return;
            _named = true;
            SetError("");
            Later();
        }
    }
    public string Definition { get => _definition; set { if (Set(ref _definition, value)) OnTexts(); } }
    public string Exclude { get => _exclude; set { if (Set(ref _exclude, value)) OnTexts(); } }
    public string OwnWords { get => _words; set => Set(ref _words, value); }
    public string NameError => _error;
    public bool HasNameError => _error.Length > 0;

    void SetError(string error)
    {
        _error = error;
        Raise(nameof(NameError));
        Raise(nameof(HasNameError));
    }

    public bool IsSpeech { get => _dto.Kind == CategoryKinds.Speech; set { if (value) SetKind(CategoryKinds.Speech); } }
    public bool IsSound { get => _dto.Kind == CategoryKinds.Sound; set { if (value) SetKind(CategoryKinds.Sound); } }
    public bool IsSpeechOrSound { get => _dto.Kind == CategoryKinds.SpeechOrSound; set { if (value) SetKind(CategoryKinds.SpeechOrSound); } }
    public bool ShowsSounds => _dto.Kind != CategoryKinds.Speech;
    /// <summary>The three kinds of one row are a group of their own.</summary>
    public string KindGroup => "DraftKind-" + Id;

    void SetKind(string kind)
    {
        if (kind != _dto.Kind) _ = _draft.ChangeAsync(Id, new AssistantDraftCategoryRequest(Change: new CategoryUpdateRequest(Kind: kind)));
    }

    public void OnSounds() => _ = _draft.ChangeAsync(Id, new AssistantDraftCategoryRequest(Change: new CategoryUpdateRequest(SoundGroups: [.. Sounds.Where(s => s.IsOn).Select(s => s.Group)])));

    public void OnTexts()
    {
        if (_loading) return;
        _texted = true;
        Later();
    }

    public void Remove(AssistantDraftExample example)
    {
        if (CanType && Examples.Remove(example)) OnTexts();
    }

    void Later()
    {
        _save.Stop();
        _save.Interval = Soon;
        _save.Start();
    }

    /// <summary>Saves run one after another, so an older text never lands after a newer one. False when something typed is not stored.</summary>
    public Task<bool> FlushAsync()
    {
        _save.Stop();
        return _saving = SaveAfterAsync(_saving);
    }

    async Task<bool> SaveAfterAsync(Task before)
    {
        await before;
        var (named, texted) = (_named, _texted);
        if (!named && !texted) return !HasNameError;
        (_named, _texted) = (false, false);
        _saves++;
        ApiErrorDto? error;
        try { error = await SendAsync(named, texted); }
        finally { _saves--; }
        if (error is not null && error.Code != ErrorCodes.AssistantGone)
        {
            // Not stored: it stays as typed, and is sent again by itself once Clipper answers.
            (_named, _texted) = (_named || named && !HasNameError, _texted || texted);
            if (error.Code == ErrorCodes.HostUnreachable)
            {
                _save.Interval = TimeSpan.FromSeconds(3);
                _save.Start();
            }
            else _draft.Fail(error);
        }
        return error is null && !HasNameError;
    }

    async Task<ApiErrorDto?> SendAsync(bool named, bool texted)
    {
        var texts = texted ? new CategoryUpdateRequest(Definition: _definition, Examples: [.. Examples.Select(e => e.Text.Trim()).Where(e => e.Length > 0)], Exclude: _exclude) : new CategoryUpdateRequest();
        var error = await _draft.ChangeAsync(Id, new AssistantDraftCategoryRequest(Change: named ? texts with { Name = _name } : texts));
        if (error?.Code.StartsWith("category.name_", StringComparison.Ordinal) != true) return error;
        // A name that is not valid does not hold back the texts typed with it.
        SetError(Words.Error(error.Code, error.Args));
        return texted ? await _draft.ChangeAsync(Id, new AssistantDraftCategoryRequest(Change: texts)) : null;
    }

    async Task AgainAsync()
    {
        await FlushAsync();
        _draft.Write(Id, _words);
        OwnWords = "";
    }

    public void Update(AssistantDraftCategoryDto dto)
    {
        _dto = dto;
        _loading = true;
        _on = dto.On;
        // The Engine trims what it stores: a field that is the same but for its spaces keeps what is typed.
        static string Keep(string typed, string stored) => typed.Trim() == stored ? typed : stored;
        if (!_named && _saves == 0 && !HasNameError) _name = Keep(_name, dto.Name);
        if (!_texted && _saves == 0)
        {
            _definition = Keep(_definition, dto.Text.Definition);
            _exclude = Keep(_exclude, dto.Text.Exclude);
            // An example just added, still empty, stays.
            if (!Examples.Select(e => e.Text.Trim()).Where(e => e.Length > 0).SequenceEqual(dto.Text.Examples))
            {
                Examples.Clear();
                foreach (var example in dto.Text.Examples) Examples.Add(new AssistantDraftExample(this, example));
            }
        }
        foreach (var sound in Sounds) sound.Show(dto.SoundGroups.Contains(sound.Group));
        _loading = false;
        Raise(string.Empty);
    }
}

/// <summary>M6.2: a wiki page a draft comes from, opened in the browser.</summary>
public sealed class AssistantDraftPage(AssistantViewModel owner, AssistantDraftPageDto dto)
{
    public string Title => dto.Title;
    public ICommand OpenCommand { get; } = new RelayCommand(() => owner.OpenPage(dto.Address));
}
