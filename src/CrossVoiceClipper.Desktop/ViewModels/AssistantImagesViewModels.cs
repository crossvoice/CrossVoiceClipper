using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Media;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>D292 (248 A, 251): images with a question. I paste (Ctrl + V), drop or choose up to 10 in the box, each a numbered thumbnail with its «×»; each goes to the
/// Engine as I add it, and the question names them. A pasted text and images do not go together: the later one takes the earlier one's place, which can be brought back. In my
/// question the same thumbnails go above the words, and a click opens the image larger over the conversation, with ← and → to the others.</summary>
public sealed partial class AssistantViewModel
{
    /// <summary>The images in the box, in the order I added them.</summary>
    public ObservableCollection<AssistantBoxImage> Images { get; } = [];
    /// <summary>The PNGs this window sent, to show them without asking the Host again.</summary>
    readonly Dictionary<Guid, byte[]> _imageBytes = [];
    /// <summary>What the box says of the images: one that could not be added, the ones left out, or what took the place of what.</summary>
    string? _imageNote;
    bool _imageNoteWarns;
    /// <summary>A pasted text the images took the place of, or the images a pasted text took the place of, to bring back.</summary>
    string? _textAside;
    List<AssistantBoxImage>? _imagesAside;
    int _adding;
    AssistantImageViewer? _viewer;

    /// <summary>Where an image's PNG comes from; the off-screen renders give their own.</summary>
    public Func<Guid, Guid, CancellationToken, Task<byte[]>> ImageSource { get; set; } = null!;

    AssistantImagesDto? ImagesInfo => _info?.Images;
    int MostImages => ImagesInfo?.Most ?? 10;
    bool ImagesRead => ImagesInfo?.State is null or AssistantImageStates.Ready;

    public bool HasImages => Images.Count > 0;
    public bool CanAddImages => _adding == 0 && Images.Count < MostImages;
    public bool IsImagesDim => HasImages && !ImagesRead;
    public string ImagesCount => Loc.Plural("Assistant.Image.Count", Images.Count);
    public string ImagesMost => Loc.Format(MostImages < 10 ? "Assistant.Image.Most.Here" : "Assistant.Image.Most", ("most", MostImages));
    public string ImagesPrivate => Loc.Text("Assistant.Image.Private");
    public string ImageAddText => Loc.Text("Assistant.Image.Add");

    /// <summary>The box's line about the images: why they cannot go with this model, or the last thing that happened to them, or that there are as many as a question takes.</summary>
    public string ImagesNote => HasImages && ImagesInfo?.State == AssistantImageStates.Model ? Loc.Format("Assistant.Image.Model", ("model", _info?.Model ?? ""))
        : HasImages && ImagesInfo?.State == AssistantImageStates.Missing ? Loc.Format("Assistant.Image.Missing", ("model", _info?.Model ?? ""))
        : _imageNote ?? (HasImages && Images.Count >= MostImages ? Loc.Format("Assistant.Image.Full", ("most", MostImages)) : "");
    public bool ImagesNoteWarns => HasImages && !ImagesRead || _imageNoteWarns;
    public bool ShowImagesNote => ImagesNote.Length > 0;
    public bool CanRestore => _textAside is not null || _imagesAside is not null;
    public string RestoreText => Loc.Text(_textAside is not null ? "Assistant.Image.Replaced.Restore" : "Assistant.Image.ReplacedBy.Restore");
    public ICommand RestoreCommand => new RelayCommand(Restore);

    public bool HasViewer => _viewer is not null;
    public AssistantImageViewer? Viewer => _viewer;

    void Note(string? text, bool warns = false)
    {
        (_imageNote, _imageNoteWarns) = (text, warns);
        RaiseImages();
    }

    void RaiseImages()
    {
        for (var i = 0; i < Images.Count; i++) Images[i].Number = i + 1;
        foreach (var name in new[] { nameof(HasImages), nameof(CanAddImages), nameof(IsImagesDim), nameof(ImagesCount), nameof(ImagesMost), nameof(ImagesNote), nameof(ImagesNoteWarns),
                     nameof(ShowImagesNote), nameof(CanRestore), nameof(RestoreText) }) Raise(name);
        RaiseSending();
    }

    /// <summary>Images pasted, dropped or chosen: read one after another, each written as PNG off the window's thread and sent, until the box holds as many as a question takes.</summary>
    public async Task AddImagesAsync(IReadOnlyList<Func<byte[]>> reads)
    {
        if (reads.Count == 0) return;
        SetError(null);
        // A pasted text and images do not go together: the images take its place, and it can be brought back.
        if (_pastedText is not null)
        {
            _textAside = _pastedText;
            _imagesAside = null;
            SetPasted(null);
            Note(Loc.Text("Assistant.Image.Replaced"));
        }
        else
        {
            Drop(_imagesAside);
            _imagesAside = null;
            _textAside = null;
            Note(null);
        }
        var left = 0;
        foreach (var read in reads)
        {
            if (Images.Count + _adding >= MostImages)
            {
                left++;
                continue;
            }
            _adding++;
            RaiseImages();
            var id = _id;
            try
            {
                var png = await Task.Run(read);
                var dto = await _shell.Client.AddAssistantImageAsync(id, png);
                // «+» meanwhile: the image was the old conversation's.
                if (id != _id) continue;
                _imageBytes[dto.Id] = png;
                Images.Add(new AssistantBoxImage(this, dto, png));
            }
            catch (CoverProblemException ex) { Note(Loc.Text(PastedImaging.ProblemKey(ex.Problem)), warns: true); }
            catch (HostApiException ex) { SetError(ex.Error); }
            finally
            {
                _adding--;
                RaiseImages();
            }
        }
        if (left > 0) Note(Loc.Plural("Assistant.Image.Left", left, ("most", MostImages)), warns: true);
    }

    public void RemoveImage(AssistantBoxImage image)
    {
        Images.Remove(image);
        Drop([image]);
        Note(null);
    }

    /// <summary>Images that are gone from the box leave the Engine's memory too, so a later one never takes the place of one still there.</summary>
    void Drop(IEnumerable<AssistantBoxImage>? images)
    {
        foreach (var image in images ?? []) _ = ForgetImageAsync(_id, image.Dto.Id);
    }

    async Task ForgetImageAsync(Guid talk, Guid image)
    {
        try { await _shell.Client.RemoveAssistantImageAsync(talk, image); }
        catch (HostApiException) { }
    }

    /// <summary>A pasted text took the images' place: they wait aside.</summary>
    void SetImagesAside()
    {
        if (Images.Count == 0) return;
        _imagesAside = [.. Images];
        _textAside = null;
        Images.Clear();
        Note(Loc.Text("Assistant.Image.ReplacedBy"));
    }

    void Restore()
    {
        if (_textAside is { } text)
        {
            _textAside = null;
            Drop([.. Images]);
            Images.Clear();
            SetPasted(text);
        }
        else if (_imagesAside is { } images)
        {
            _imagesAside = null;
            SetPasted(null);
            foreach (var image in images) Images.Add(image);
        }
        Note(null);
    }

    /// <summary>The box is emptied: a question went, or another conversation began.</summary>
    void ClearImages()
    {
        Images.Clear();
        (_textAside, _imagesAside) = (null, null);
        Note(null);
    }

    /// <summary>An image of the conversation as PNG: one this window sent, or the Host's.</summary>
    public async Task<byte[]?> ImageBytesAsync(Guid image)
    {
        if (_imageBytes.TryGetValue(image, out var known)) return known;
        try
        {
            var bytes = await ImageSource(_id, image, CancellationToken.None);
            _imageBytes[image] = bytes;
            return bytes;
        }
        catch (HostApiException) { return null; }
    }

    /// <summary>The image clicked in a question, larger, over the conversation.</summary>
    public void OpenViewer(IReadOnlyList<AssistantShownImage> images, int index)
    {
        _viewer = new AssistantImageViewer(this, images, index);
        Raise(nameof(Viewer));
        Raise(nameof(HasViewer));
    }

    public void CloseViewer()
    {
        if (_viewer is null) return;
        _viewer = null;
        Raise(nameof(Viewer));
        Raise(nameof(HasViewer));
    }
}

/// <summary>An image in the box: its thumbnail, its number and its «×».</summary>
public sealed class AssistantBoxImage : ObservableObject
{
    int _number;

    public AssistantBoxImage(AssistantViewModel owner, AssistantImageDto dto, byte[] png)
    {
        Dto = dto;
        Thumbnail = CoverImaging.Thumbnail(png, 184);
        RemoveCommand = new RelayCommand(() => owner.RemoveImage(this));
    }

    public AssistantImageDto Dto { get; }
    public ImageSource? Thumbnail { get; }
    public ICommand RemoveCommand { get; }
    public string RemoveText => Loc.Text("Assistant.Image.Remove");

    public int Number
    {
        get => _number;
        set
        {
            if (Set(ref _number, value)) Raise(nameof(Name));
        }
    }

    public string Name => Loc.Format("Assistant.Image.Number", ("number", _number));
}

/// <summary>An image of a question (251 A): its thumbnail above the words, read from the Host once it is shown, and a click that opens it larger.</summary>
public sealed class AssistantShownImage : ObservableObject
{
    readonly AssistantViewModel _owner;
    ImageSource? _thumbnail;
    bool _loading;

    public AssistantShownImage(AssistantViewModel owner, AssistantWords words, AssistantImageDto dto, int number, Func<IReadOnlyList<AssistantShownImage>> all)
    {
        (_owner, Words, Dto, Number) = (owner, words, dto, number);
        OpenCommand = new RelayCommand(() => owner.OpenViewer(all(), Number - 1));
    }

    public AssistantImageDto Dto { get; }
    public AssistantWords Words { get; }
    public int Number { get; }
    public string Name => Words.Format("Assistant.Image.Number", ("number", Number));
    public ICommand OpenCommand { get; }

    public ImageSource? Thumbnail
    {
        get
        {
            if (_thumbnail is null && !_loading) _ = LoadAsync();
            return _thumbnail;
        }
    }

    async Task LoadAsync()
    {
        _loading = true;
        if (await _owner.ImageBytesAsync(Dto.Id) is { } png)
        {
            _thumbnail = CoverImaging.Thumbnail(png, 168);
            Raise(nameof(Thumbnail));
        }
    }
}

/// <summary>251 A: an image of a question opened over the conversation, with its number of how many, its size, «‹ ›» and «Cerrar».</summary>
public sealed class AssistantImageViewer : ObservableObject
{
    readonly AssistantViewModel _owner;
    readonly IReadOnlyList<AssistantShownImage> _images;
    int _index;
    ImageSource? _picture;

    public AssistantImageViewer(AssistantViewModel owner, IReadOnlyList<AssistantShownImage> images, int index)
    {
        (_owner, _images, _index) = (owner, images, Math.Clamp(index, 0, images.Count - 1));
        PreviousCommand = new RelayCommand(() => Move(-1), () => _index > 0);
        NextCommand = new RelayCommand(() => Move(1), () => _index < _images.Count - 1);
        CloseCommand = new RelayCommand(owner.CloseViewer);
        _ = LoadAsync();
    }

    AssistantShownImage Shown => _images[_index];
    AssistantWords Words => Shown.Words;
    public int Number => _index + 1;
    public string Title => Words.Format("Assistant.Image.Viewer", ("number", Number), ("total", _images.Count));
    public string Size => $"{Words.Whole(Shown.Dto.Width)} × {Words.Whole(Shown.Dto.Height)}";
    public string Counter => Words.Format("Assistant.Figure.Of", ("done", Words.Whole(Number)), ("total", Words.Whole(_images.Count)));
    public string Note => Words["Assistant.Image.Viewer.Note"];
    public string CloseText => Words["Common.Close"];
    public string PreviousText => Words["Assistant.Image.Viewer.Previous"];
    public string NextText => Words["Assistant.Image.Viewer.Next"];
    public bool HasMore => _images.Count > 1;
    public ImageSource? Picture => _picture;
    public ICommand PreviousCommand { get; }
    public ICommand NextCommand { get; }
    public ICommand CloseCommand { get; }

    public void Move(int step)
    {
        var next = Math.Clamp(_index + step, 0, _images.Count - 1);
        if (next == _index) return;
        _index = next;
        _picture = null;
        Raise(string.Empty);
        CommandManager.InvalidateRequerySuggested();
        _ = LoadAsync();
    }

    async Task LoadAsync()
    {
        var index = _index;
        if (await _owner.ImageBytesAsync(_images[index].Dto.Id) is not { } png || index != _index) return;
        _picture = CoverImaging.Thumbnail(png, Math.Min(_images[index].Dto.Width, 1600));
        Raise(nameof(Picture));
    }
}
