using System.Collections.ObjectModel;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>A name looked for, while the list is being changed.</summary>
public sealed class SpokenNameItem(NameSearchPanel owner, string name)
{
    public string Name => name;
    public string RemoveText => Loc.Format("Voices.Named.Remove", ("name", name));
    public ICommand RemoveCommand { get; } = new RelayCommand(() => owner.Remove(name));
}

/// <summary>D307 (261 A, 262): «Buscar donde dicen su nombre» on a character: its switch, how often the name is said, and the names looked
/// for, which can be changed.</summary>
public sealed class NameSearchPanel : ObservableObject
{
    public const int MaxNames = 5;

    readonly CharacterPanel _panel;
    readonly Func<bool?, IReadOnlyList<string>?, Task> _save;
    VoiceNamedDto? _dto;
    bool _editing;
    bool _writes;
    bool _saving;
    string _newName = "";
    string? _error;

    public NameSearchPanel(CharacterPanel panel, ICommand showSamples, Func<bool?, IReadOnlyList<string>?, Task> save) : base(followLanguage: true)
    {
        _panel = panel;
        _save = save;
        ShowSamplesCommand = showSamples;
        EditCommand = new RelayCommand(Edit);
        CancelCommand = new RelayCommand(() => IsEditing = false);
        AddCommand = new RelayCommand(() => Add(), () => NewName.Trim().Length > 0);
        SaveCommand = new RelayCommand(async () => await SaveNamesAsync(), () => !_saving);
    }

    public bool IsShown => _dto is not null;
    public bool IsOn
    {
        get => _dto?.On ?? false;
        set { if (value != IsOn && !_saving) _ = SaveAsync(value, null); }
    }
    public bool CanChange => !_saving;
    public bool IsNobody => _dto is { On: true, Mentions: 0 };
    public bool ShowNames => IsOn && !IsEditing;
    public IReadOnlyList<string> Names => _dto?.Names ?? [];
    string Quoted => string.Join(", ", Names.Select(n => Loc.Format("Voices.Quote", ("text", n))));

    public string Text => _dto is not { } dto ? ""
        : !dto.On ? Loc.Text(_panel.IsRecognized ? "Voices.Named.OffRecognized" : "Voices.Named.OffByHand")
        : dto.Mentions == 0 ? Loc.Format("Voices.Named.Nobody", ("names", Quoted))
        : Loc.Format("Voices.Named.Text", ("names", Quoted), ("times", Loc.Plural("Voices.Named.Times", dto.Mentions)), ("files", Loc.Plural("Voices.Count.Files", dto.Items)));

    public bool IsEditing
    {
        get => _editing;
        private set
        {
            if (!Set(ref _editing, value)) return;
            if (!value) _writes = false;
            Error = null;
            NewName = "";
            Raise(nameof(ShowNames));
        }
    }
    public ObservableCollection<SpokenNameItem> Edited { get; } = [];
    public bool CanAdd => Edited.Count < MaxNames;
    /// <summary>Where the keyboard is while the names are changed: the field, or «Guardar» with no room for another.</summary>
    public bool Writes => _writes && CanAdd;
    public bool OnlySaves => _writes && !CanAdd;
    public string NewName
    {
        get => _newName;
        set { if (Set(ref _newName, value)) Error = null; }
    }

    public ICommand ShowSamplesCommand { get; }
    public ICommand EditCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand AddCommand { get; }
    public ICommand SaveCommand { get; }

    public string? Error
    {
        get => _error;
        private set { Set(ref _error, value); Raise(nameof(HasError)); }
    }
    public bool HasError => Error is not null;

    public void Update(VoiceNamedDto? dto)
    {
        _dto = dto;
        // Turned off elsewhere (another tab, or by itself with the third reference): nothing left to change.
        if (dto is not { On: true }) IsEditing = false;
        Raise(string.Empty);
    }

    void Edit()
    {
        Edited.Clear();
        foreach (var name in Names) Edited.Add(new SpokenNameItem(this, name));
        IsEditing = true;
        Changed();
    }

    /// <summary>The keyboard goes back to the names, also when what had it is gone (a name taken out, the field with the fifth one).</summary>
    void Changed()
    {
        _writes = false;
        Raise(nameof(Writes));
        Raise(nameof(OnlySaves));
        _writes = true;
        Raise(nameof(CanAdd));
        Raise(nameof(Writes));
        Raise(nameof(OnlySaves));
    }

    internal void Remove(string name)
    {
        if (Edited.FirstOrDefault(n => n.Name == name) is { } item) Edited.Remove(item);
        Changed();
    }

    void Add()
    {
        var name = NewName.Trim();
        if (name.Length == 0 || !CanAdd) return;
        if (Edited.All(n => !string.Equals(n.Name, name, StringComparison.CurrentCultureIgnoreCase))) Edited.Add(new SpokenNameItem(this, name));
        NewName = "";
        Changed();
    }

    /// <summary>What is written and not added yet counts too. With no names left, the character's own again; its own as they were stay its
    /// own, so they follow it when it is renamed.</summary>
    async Task SaveNamesAsync()
    {
        Add();
        if (_dto is { OwnNames: true } && Edited.Select(n => n.Name).SequenceEqual(Names)) IsEditing = false;
        else await SaveAsync(null, [.. Edited.Select(n => n.Name)]);
    }

    async Task SaveAsync(bool? on, IReadOnlyList<string>? names)
    {
        if (_saving) return;
        _saving = true;
        Error = null;
        Raise(nameof(CanChange));
        try
        {
            await _save(on, names);
            IsEditing = false;
        }
        catch (HostApiException ex)
        {
            Error = VoiceText.NameError(ex);
        }
        finally
        {
            _saving = false;
            // A switch that could not be saved goes back to what is stored.
            Raise(string.Empty);
            if (IsEditing) Changed();
        }
    }
}
