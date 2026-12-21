using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using Microsoft.Win32;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>«Editar portada» (183 A2, D254): takes a PNG or JPEG image chosen, dropped or pasted, frames it in a square and saves what is
/// inside as the project's cover, or removes the cover. The image itself is only read.</summary>
public partial class ProjectCoverDialog : Window
{
    /// <summary>The frame's side inside the stage's border.</summary>
    const double Frame = 248;

    readonly ShellViewModel _shell;
    readonly ProjectDto _project;
    BitmapSource? _image;
    BitmapSource? _current;
    CoverFraming? _framing;
    string _source = "";
    CoverProblem? _problem;
    Point? _panFrom;
    Point _panCenter;
    bool _syncing;
    bool _busy;
    int _reading;

    public ProjectCoverDialog(ShellViewModel shell, ProjectDto project)
    {
        _shell = shell;
        _project = project;
        InitializeComponent();
        var item = new ProjectItem(project);
        ProjectName.Text = LookName.Text = project.Name;
        LookMeta.Text = item.Subtitle;
        Initials.Initials = item.Initials;
        Initials.Background = item.CoverBrush;
        Loaded += async (_, _) =>
        {
            Stage.Focus();
            if (project.Cover is not null) await ReadCurrentAsync();
        };
        PreviewDragEnter += Over;
        PreviewDragOver += Over;
        PreviewDragLeave += (_, _) => DropMark.Visibility = Visibility.Collapsed;
        PreviewDrop += (_, e) =>
        {
            DropMark.Visibility = Visibility.Collapsed;
            e.Handled = true;
            if (!_busy) _ = TakeAsync(e.Data, CoverProblem.NotImage);
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.V || Keyboard.Modifiers != ModifierKeys.Control || _busy) return;
            e.Handled = true;
            IDataObject? data = null;
            try { data = Clipboard.GetDataObject(); }
            catch (System.Runtime.InteropServices.ExternalException) { }
            _ = TakeAsync(data, CoverProblem.ClipboardEmpty);
        };
        MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
        Closing += (_, e) => e.Cancel = _busy && DialogResult != true;
        Present(null);
    }

    /// <summary>The project after its cover was saved or removed.</summary>
    public ProjectDto? Result { get; private set; }

    /// <summary>The framing of the image being placed; null while the current cover, or none, shows.</summary>
    public CoverFraming? Framing => _framing;
    public CoverProblem? Problem => _problem;

    // ------------------------------------------------------------------ the image

    async Task ReadCurrentAsync()
    {
        try
        {
            var bytes = await _shell.Client.ProjectCoverAsync(_project.Id);
            _current = await Task.Run(() => CoverImaging.Read(bytes).Image);
        }
        // It cannot be shown; it can still be removed or replaced.
        catch (Exception ex) when (ex is HostApiException or CoverProblemException) { }
        Present(_problem);
    }

    async Task TakeAsync(IDataObject? data, CoverProblem nothing)
    {
        try
        {
            if (data is null) Present(nothing);
            else await TakeFromAsync(data, nothing);
        }
        // Another program holds what was pasted or dropped, or took it back.
        catch (System.Runtime.InteropServices.ExternalException) { Present(nothing); }
        catch (CoverProblemException ex) { Present(ex.Problem); }
    }

    async Task TakeFromAsync(IDataObject data, CoverProblem nothing)
    {
        if (data.GetDataPresent(DataFormats.FileDrop) && data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files)
        {
            if (files.Length > 1) Present(CoverProblem.DropOne);
            else await UseFileAsync(files[0]);
            return;
        }
        // A browser and most editors copy the image as PNG too, with its transparency.
        if (data.GetDataPresent("PNG") && data.GetData("PNG") is MemoryStream png)
        {
            var bytes = png.ToArray();
            await UseAsync(() => CoverImaging.Read(bytes), Loc.Text("Cover.Pasted"));
            return;
        }
        if (!data.GetDataPresent(DataFormats.Bitmap) || data.GetData(DataFormats.Bitmap, autoConvert: true) is not BitmapSource bitmap)
        {
            Present(nothing);
            return;
        }
        // The clipboard's bitmap belongs to this thread, so it is copied here.
        Use(new CoverPicture(CoverImaging.FromClipboard(bitmap), bitmap.PixelWidth, bitmap.PixelHeight), Loc.Text("Cover.Pasted"));
    }

    public Task UseFileAsync(string path) => UseAsync(() => CoverImaging.Read(CoverImaging.ReadFile(path)), Path.GetFileName(path));

    async Task UseAsync(Func<CoverPicture> read, string name)
    {
        var turn = ++_reading;
        try
        {
            var picture = await Task.Run(read);
            // A newer choice wins.
            if (turn == _reading && !_busy) Use(picture, name);
        }
        catch (CoverProblemException ex)
        {
            if (turn == _reading) Present(ex.Problem);
        }
    }

    void Use(CoverPicture picture, string name)
    {
        _reading++;
        _image = picture.Image;
        _framing = new CoverFraming(_image.PixelWidth, _image.PixelHeight);
        _source = Loc.Format("Cover.Source", ("name", name), ("width", picture.Width), ("height", picture.Height));
        _panFrom = null;
        Present(null);
        Stage.Focus();
    }

    // ------------------------------------------------------------------ what shows

    void Present(CoverProblem? problem)
    {
        _problem = problem;
        var shown = _image ?? _current;
        Empty.Visibility = shown is null ? Visibility.Visible : Visibility.Collapsed;
        Backdrop.Visibility = shown is null ? Visibility.Collapsed : Visibility.Visible;
        Picture.Source = shown;
        LookBrush.ImageSource = shown;
        Look.Visibility = shown is null ? Visibility.Collapsed : Visibility.Visible;
        Initials.Visibility = shown is null ? Visibility.Visible : Visibility.Collapsed;
        Tools.Visibility = _framing is null ? Visibility.Collapsed : Visibility.Visible;
        Stage.Cursor = _framing is not null ? Cursors.SizeAll : Cursors.Hand;
        SourceText.Text = _source;
        SourceText.Visibility = _framing is null ? Visibility.Collapsed : Visibility.Visible;
        StateText.Margin = new Thickness(0, _framing is null ? 12 : 4, 0, 0);
        StateText.Text = Loc.Text(_framing is not null ? "Cover.Hint" : _project.Cover is not null ? "Cover.Current" : "Cover.None");
        ErrorText.Message = problem is { } p ? Loc.Text("Cover.Problem." + p) : null;
        ErrorText.Visibility = problem is null ? Visibility.Collapsed : Visibility.Visible;
        ChooseText.Text = Loc.Text(shown is null ? "Cover.Choose" : "Cover.ChooseOther");
        RemoveButton.Visibility = _project.Cover is null ? Visibility.Collapsed : Visibility.Visible;
        Save.IsEnabled = _framing is not null && !_busy;
        Place();
    }

    /// <summary>Draws the image where the framing has it, in the stage and in «Así se verá».</summary>
    void Place()
    {
        if ((_image ?? _current) is not { } shown) return;
        var framing = _framing;
        if (framing is null)
        {
            // The current cover, whole in the frame as Proyectos draws it.
            framing = new CoverFraming(shown.PixelWidth, shown.PixelHeight);
            framing.ShowWhole();
        }
        var at = framing.Bounds(Frame);
        Canvas.SetLeft(Picture, at.X);
        Canvas.SetTop(Picture, at.Y);
        (Picture.Width, Picture.Height) = (at.Width, at.Height);
        var region = framing.Region;
        LookBrush.Viewbox = new Rect((double)region.X / shown.PixelWidth, (double)region.Y / shown.PixelHeight,
            (double)region.Width / shown.PixelWidth, (double)region.Height / shown.PixelHeight);
        if (_framing is null) return;
        // Each step of the slider multiplies the zoom by the same, from «whole» to the closest one.
        _syncing = true;
        ZoomSlider.Value = framing.MaxZoom > 1 ? Math.Log(framing.Zoom) / Math.Log(framing.MaxZoom) : 0;
        ZoomSlider.IsEnabled = framing.MaxZoom > 1;
        _syncing = false;
        Whole.IsEnabled = framing.Zoom > 1;
    }

    // ------------------------------------------------------------------ framing

    void ZoomMoved(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_syncing || _framing is not { } framing) return;
        framing.ZoomTo(Math.Pow(framing.MaxZoom, e.NewValue));
        Place();
    }

    void ShowWhole(object sender, RoutedEventArgs e)
    {
        _framing?.ShowWhole();
        Place();
    }

    Point InFrame(MouseEventArgs e) => e.GetPosition(Backdrop);

    void StagePress(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        Stage.Focus();
        if (_busy) return;
        if (_framing is not { } framing)
        {
            ChooseFile(sender, e);
            return;
        }
        if (Stage.CaptureMouse()) (_panFrom, _panCenter) = (InFrame(e), new Point(framing.CenterX, framing.CenterY));
    }

    void StageMove(object sender, MouseEventArgs e)
    {
        if (_panFrom is not { } from || _framing is not { } framing) return;
        var to = InFrame(e);
        var pixels = framing.PixelsPer(Frame);
        framing.MoveTo(_panCenter.X - (to.X - from.X) * pixels, _panCenter.Y - (to.Y - from.Y) * pixels);
        Place();
    }

    void StageRelease(object sender, MouseButtonEventArgs e) => Stage.ReleaseMouseCapture();
    void StageLost(object sender, MouseEventArgs e) => _panFrom = null;

    void StageWheel(object sender, MouseWheelEventArgs e)
    {
        if (_framing is not { } framing || _busy) return;
        e.Handled = true;
        framing.ZoomTo(framing.Zoom * Math.Pow(1.15, e.Delta / 120.0), framing.At(InFrame(e), Frame));
        Place();
    }

    void StageKey(object sender, KeyEventArgs e)
    {
        if (_busy) return;
        if (_framing is not { } framing)
        {
            if (e.Key is not (Key.Enter or Key.Space)) return;
            e.Handled = true;
            ChooseFile(sender, e);
            return;
        }
        var step = (Keyboard.Modifiers == ModifierKeys.Shift ? 48 : 12) * framing.PixelsPer(Frame);
        switch (e.Key)
        {
            case Key.Left: framing.MoveTo(framing.CenterX - step, framing.CenterY); break;
            case Key.Right: framing.MoveTo(framing.CenterX + step, framing.CenterY); break;
            case Key.Up: framing.MoveTo(framing.CenterX, framing.CenterY - step); break;
            case Key.Down: framing.MoveTo(framing.CenterX, framing.CenterY + step); break;
            case Key.Add or Key.OemPlus: framing.ZoomTo(framing.Zoom * 1.15); break;
            case Key.Subtract or Key.OemMinus: framing.ZoomTo(framing.Zoom / 1.15); break;
            default: return;
        }
        e.Handled = true;
        Place();
    }

    // ------------------------------------------------------------------ choosing, dropping, saving

    void Over(object sender, DragEventArgs e)
    {
        var takes = !_busy && (e.Data.GetDataPresent(DataFormats.FileDrop) || e.Data.GetDataPresent("PNG") || e.Data.GetDataPresent(DataFormats.Bitmap));
        e.Effects = takes ? DragDropEffects.Copy : DragDropEffects.None;
        DropMark.Visibility = takes ? Visibility.Visible : Visibility.Collapsed;
        e.Handled = true;
    }

    async void ChooseFile(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = Loc.Text("Project.Cover.Edit"), CheckFileExists = true, Filter = Loc.Text("Cover.Picker") + "|*.png;*.jpg;*.jpeg",
        };
        if (dialog.ShowDialog(this) == true) await UseFileAsync(dialog.FileName);
    }

    async void SaveCover(object sender, RoutedEventArgs e)
    {
        if (_busy || _image is not { } image || _framing is not { } framing) return;
        var region = framing.Region;
        await RunAsync(async () => Result = await _shell.Client.SetProjectCoverAsync(_project.Id, await Task.Run(() => CoverImaging.Encode(image, region))));
    }

    async void RemoveCover(object sender, RoutedEventArgs e)
    {
        if (!_busy) await RunAsync(async () => Result = await _shell.Client.RemoveProjectCoverAsync(_project.Id));
    }

    async Task RunAsync(Func<Task> work)
    {
        _busy = true;
        Save.IsEnabled = RemoveButton.IsEnabled = Choose.IsEnabled = false;
        try
        {
            await work();
            _busy = false;
            DialogResult = true;
            return;
        }
        catch (HostApiException ex)
        {
            ErrorText.Message = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
            ErrorText.Visibility = Visibility.Visible;
        }
        catch (CoverProblemException ex) { Present(ex.Problem); }
        // Whatever failed, the dialog can be closed.
        finally { _busy = false; }
        RemoveButton.IsEnabled = Choose.IsEnabled = true;
        Save.IsEnabled = _framing is not null;
    }

    void Cancel(object sender, RoutedEventArgs e)
    {
        if (!_busy) DialogResult = false;
    }
}
