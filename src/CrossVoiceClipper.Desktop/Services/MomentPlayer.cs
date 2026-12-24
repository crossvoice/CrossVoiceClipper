using System.IO;
using System.Windows;
using System.Windows.Media;
using CrossVoiceClipper.Desktop.ViewModels;

namespace CrossVoiceClipper.Desktop.Services;

/// <summary>The video of a moment in Voces (163 A): a WPF <see cref="MediaPlayer"/> drawn through a <see cref="VideoDrawing"/>. Windows' player refuses a good cut
/// now and then (<c>MILAVERR_UNEXPECTEDWMPFAILURE</c>, seen when a video is opened while the one before still opens), and the same file opens the next time. So a
/// refused one is opened again in a new player, where it was, and only the third refusal is told (<see cref="Failed"/>), with what Windows said in the diagnostics.</summary>
public sealed class MomentPlayer
{
    const int Tries = 3;

    readonly VideoDrawing _drawing = new() { Rect = new Rect(0, 0, 16, 9) };
    MediaPlayer _media;
    Uri? _file;
    int _tried;
    // Where it was asked to be: a player opened again goes back there.
    TimeSpan _from;
    bool _plays;

    public MomentPlayer()
    {
        Brush = new DrawingBrush(_drawing) { Stretch = Stretch.Uniform };
        _media = New();
    }

    public Brush Brush { get; }
    /// <summary>How many times a refused video was opened again since the player was made, for the checks.</summary>
    public int Reopened { get; private set; }

    public double Volume => _media.Volume;

    public event Action? Opened;
    public event Action? Ended;
    /// <summary>Windows refused the video every time.</summary>
    public event Action? Failed;

    public TimeSpan Position
    {
        get => _media.Position;
        set => _media.Position = _from = value;
    }

    /// <summary>Opens a cut, paused at its start.</summary>
    public void Open(string path)
    {
        _file = new Uri(path, UriKind.Absolute);
        _tried = 0;
        _from = TimeSpan.Zero;
        _plays = false;
        // The one before may still be opening.
        _media.Close();
        Start();
    }

    public void Play()
    {
        _plays = true;
        _media.Play();
    }

    public void Pause()
    {
        _plays = false;
        _media.Pause();
    }

    public void Close()
    {
        _file = null;
        _plays = false;
        _media.Close();
    }

    void Start()
    {
        _tried++;
        // Closing a player puts it back at half volume and without scrubbing. Scrubbing turned on again once the video is open left ▶
        // stuck on its first picture for as long as the video lasts, many times of each ten.
        _media.Volume = 1;
        _media.ScrubbingEnabled = true;
        _media.Open(_file!);
        if (_from > TimeSpan.Zero) _media.Position = _from;
        if (_plays) _media.Play();
        else _media.Pause();
    }

    MediaPlayer New()
    {
        // With scrubbing (Start), a paused player draws the frame at its position (n2.14: a prepared moment showed black until «Reproducir»).
        var media = new MediaPlayer();
        media.MediaEnded += (_, _) => { if (media == _media) Ended?.Invoke(); };
        media.MediaFailed += (_, e) => { if (media == _media && _file is not null) Refused(e.ErrorException); };
        media.MediaOpened += (_, _) =>
        {
            if (media != _media || _file is null) return;
            if (media.NaturalVideoWidth > 0 && media.NaturalVideoHeight > 0) _drawing.Rect = new Rect(0, 0, media.NaturalVideoWidth, media.NaturalVideoHeight);
            if (!_plays && _from == TimeSpan.Zero) DeckPanel.ShowFirstFrame(media);
            Opened?.Invoke();
        };
        _drawing.Player = media;
        return media;
    }

    void Refused(Exception error)
    {
        var file = _file;
        if (_tried >= Tries)
        {
            PcmPlayer.FailureRecorder?.Invoke(new IOException($"Windows' player refused the video of a moment {_tried} times: 0x{error.HResult:X8}", error));
            Failed?.Invoke();
            return;
        }
        _ = AgainAsync(file!, _tried);
    }

    async Task AgainAsync(Uri file, int tried)
    {
        // Not inside the refused player's own event, and with a moment for what refused it to pass.
        await Task.Delay(150 * tried);
        if (!ReferenceEquals(_file, file)) return;
        _media.Close();
        _media = New();
        Reopened++;
        Start();
    }
}
