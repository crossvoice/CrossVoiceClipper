using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Desktop.ViewModels;
using Microsoft.Win32;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>M8: the assistant's panel and its closed tab. What the screen itself holds: where the conversation is scrolled, the left edge
/// while it is dragged, and the keys of the box and the menu.</summary>
public partial class AssistantView : UserControl
{
    AssistantViewModel? _model;
    Window? _window;
    bool _atEnd = true;
    double _pressedAt, _pressedWidth;

    public AssistantView()
    {
        InitializeComponent();
        // M6.1: a list or a longer text pasted goes apart from what I write. D292: an image pasted goes to the box's images.
        DataObject.AddPastingHandler(Question, (_, e) =>
        {
            if (_model is not { } model) return;
            if (ImagesIn(e.SourceDataObject, pasted: true) is { Count: > 0 } images)
            {
                e.CancelCommand();
                _ = model.AddImagesAsync(images);
                return;
            }
            if (e.SourceDataObject.GetData(DataFormats.UnicodeText) is string text && model.Paste(text)) e.CancelCommand();
        });
        // A text box takes only text: with a capture alone in the clipboard it says that nothing can be pasted, and the handler above is never called.
        CommandManager.AddPreviewCanExecuteHandler(Question, CanPasteImages);
        CommandManager.AddPreviewExecutedHandler(Question, PasteImages);
        // With the keyboard on a button of the panel, as in the browser.
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Paste, PasteImages, CanPasteImages));
        DataContextChanged += (_, _) => Follow(DataContext as AssistantViewModel);
        Loaded += (_, _) =>
        {
            _window = Window.GetWindow(this);
            if (_window is not null) _window.PreviewMouseDown += PressedSomewhere;
        };
        Unloaded += (_, _) =>
        {
            if (_window is not null) _window.PreviewMouseDown -= PressedSomewhere;
            _window = null;
        };
    }

    void Follow(AssistantViewModel? model)
    {
        if (ReferenceEquals(_model, model)) return;
        if (_model is not null)
        {
            _model.FocusRequested -= FocusBox;
            _model.QuestionAdded -= GoToEnd;
            _model.SectionOpened -= StayHere;
        }
        _model = model;
        if (model is null) return;
        model.FocusRequested += FocusBox;
        model.QuestionAdded += GoToEnd;
        model.SectionOpened += StayHere;
        model.PropertyChanged += (_, e) =>
        {
            // The viewer takes the keyboard when it opens, for ← → and Esc; closed, the box has it again.
            if (e.PropertyName != nameof(AssistantViewModel.HasViewer) || !ReferenceEquals(_model, model)) return;
            if (model.HasViewer) Dispatcher.BeginInvoke(() => Viewer.Focus(), DispatcherPriority.Input);
            else FocusBox();
        };
    }

    void StayHere() => _atEnd = false;

    // After the layout pass that makes it visible.
    void FocusBox() => Dispatcher.BeginInvoke(() => Question.Focus(), DispatcherPriority.Input);

    void GoToEnd()
    {
        _atEnd = true;
        Messages.ScrollToEnd();
    }

    /// <summary>A new question goes to the end; what grows below follows while I am there.</summary>
    void MessagesScrolled(object sender, ScrollChangedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, Messages)) return;
        if (e.ExtentHeightChange != 0 || e.ViewportHeightChange != 0)
        {
            if (_atEnd) Messages.ScrollToEnd();
        }
        else _atEnd = Messages.VerticalOffset >= Messages.ScrollableHeight - 40;
    }

    /// <summary>Enter sends; Shift + Enter is a new line.</summary>
    void QuestionKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || (Keyboard.Modifiers & ModifierKeys.Shift) != 0) return;
        e.Handled = true;
        if (_model is { CanSend: true } model) _ = model.SendAsync(null);
    }

    void BoxPressed(object sender, MouseButtonEventArgs e) => Question.Focus();

    // ------------------------------------------------------------------ images (D292, 248 A, 251)

    /// <summary>The images in what was pasted or dropped, each read later off the window's thread: files, a PNG (a browser's or an editor's copy), or the clipboard's bitmap
    /// (a capture with Windows + Shift + S), copied here since it belongs to this thread. None when it holds only text.</summary>
    static List<Func<byte[]>>? ImagesIn(IDataObject data, bool pasted)
    {
        try
        {
            if (data.GetDataPresent(DataFormats.FileDrop) && data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files)
                return [.. files.Select(f => (Func<byte[]>)(() => PastedImaging.FromFile(f)))];
            if (data.GetDataPresent("PNG") && data.GetData("PNG") is MemoryStream png)
            {
                var bytes = png.ToArray();
                return [() => PastedImaging.FromBytes(bytes)];
            }
            // Text copied from a page may come with a picture of itself: the text wins.
            if (pasted && data.GetDataPresent(DataFormats.UnicodeText)) return null;
            if (data.GetDataPresent(DataFormats.Bitmap) && data.GetData(DataFormats.Bitmap, autoConvert: true) is BitmapSource bitmap)
            {
                BitmapSource copied;
                try { copied = CoverImaging.FromClipboard(bitmap); }
                catch (CoverProblemException ex) { return [() => throw new CoverProblemException(ex.Problem, ex)]; }
                return [() => PastedImaging.Png(copied)];
            }
        }
        // Another program holds what was pasted or dropped, or took it back.
        catch (System.Runtime.InteropServices.ExternalException) { }
        return null;
    }

    /// <summary>What is copied: the clipboard's, or what a check puts here so that it leaves mine alone.</summary>
    public Func<IDataObject?> Copied { get; set; } = Clipboard.GetDataObject;

    IDataObject? CopiedNow()
    {
        try { return Copied(); }
        // Another program holds the clipboard.
        catch (System.Runtime.InteropServices.ExternalException) { return null; }
    }

    void CanPasteImages(object sender, CanExecuteRoutedEventArgs e)
    {
        if (e.Command != ApplicationCommands.Paste || _model is null || CopiedNow() is not { } data || !HasImages(data)) return;
        e.CanExecute = true;
        e.Handled = true;
    }

    /// <summary>Ctrl + V, Shift + Insert or the menu's «Paste»: images go to the box's images; anything else is left to the text box.</summary>
    void PasteImages(object sender, ExecutedRoutedEventArgs e)
    {
        if (e.Command != ApplicationCommands.Paste || _model is not { } model || CopiedNow() is not { } data || ImagesIn(data, pasted: true) is not { Count: > 0 } images) return;
        e.Handled = true;
        _ = model.AddImagesAsync(images);
    }

    static bool HasImages(IDataObject data) => data.GetDataPresent(DataFormats.FileDrop) || data.GetDataPresent("PNG") || data.GetDataPresent(DataFormats.Bitmap);

    void ImagesDragged(object sender, DragEventArgs e)
    {
        var takes = _model is { ShowPanel: true } && HasImages(e.Data);
        e.Effects = takes ? DragDropEffects.Copy : DragDropEffects.None;
        if (takes)
        {
            DropRules.Text = Loc.Format("Assistant.Image.Drop.Rules", ("most", _model!.Info?.Images?.Most ?? 10));
            DropZone.Visibility = Visibility.Visible;
        }
        e.Handled = true;
    }

    void ImagesLeft(object sender, DragEventArgs e)
    {
        // Leaving for one of the panel's own children is not leaving it.
        if (!Panel.IsMouseOver || e.GetPosition(Panel) is var at && (at.X < 0 || at.Y < 0 || at.X > Panel.ActualWidth || at.Y > Panel.ActualHeight)) DropZone.Visibility = Visibility.Collapsed;
    }

    void ImagesDropped(object sender, DragEventArgs e)
    {
        DropZone.Visibility = Visibility.Collapsed;
        if (_model is not { } model || ImagesIn(e.Data, pasted: false) is not { Count: > 0 } images) return;
        e.Handled = true;
        _ = model.AddImagesAsync(images);
    }

    /// <summary>The image button: PNG or JPG files, several at once.</summary>
    void ChooseImages(object sender, RoutedEventArgs e)
    {
        if (_model is not { } model) return;
        var dialog = new OpenFileDialog { Title = Loc.Text("Assistant.Image.Add"), CheckFileExists = true, Multiselect = true, Filter = Loc.Text("Cover.Picker") + "|*.png;*.jpg;*.jpeg" };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true) _ = model.AddImagesAsync([.. dialog.FileNames.Select(f => (Func<byte[]>)(() => PastedImaging.FromFile(f)))]);
    }

    /// <summary>The image as tall as leaves its title, «‹ ›» and note in sight, and never under 140: in a very low window the viewer scrolls (D284).</summary>
    void ViewerResized(object sender, SizeChangedEventArgs e)
    {
        static double Taken(FrameworkElement part) => part.IsVisible ? part.ActualHeight + part.Margin.Top + part.Margin.Bottom : 0;
        ViewerPicture.MaxHeight = Math.Max(140, Viewer.ActualHeight - Taken(ViewerHead) - Taken(ViewerNav) - Taken(ViewerNote) - 2);
    }

    /// <summary>The box's thumbnails take at most a quarter of the panel's height, and scroll past it: in a low window there is still a conversation above them (D284).</summary>
    void PanelResized(object sender, SizeChangedEventArgs e) => BoxImages.MaxHeight = Math.Max(76, Math.Min(Panel.ActualHeight / 4, Panel.ActualHeight - 440));

    /// <summary>The viewer: ← and → go from one image to another, Esc closes it.</summary>
    void ViewerKey(object sender, KeyEventArgs e)
    {
        if (_model?.Viewer is not { } viewer) return;
        // In Arabic the next one is on the left, as «‹ ›» are drawn.
        var right = FlowDirection == FlowDirection.RightToLeft ? -1 : 1;
        switch (e.Key)
        {
            case Key.Left: viewer.Move(-right); break;
            case Key.Right: viewer.Move(right); break;
            case Key.Escape: _model.CloseViewer(); break;
            default: return;
        }
        e.Handled = true;
    }

    // ------------------------------------------------------------------ a template's draft (M6.1)

    /// <summary>The name's field takes the keyboard when it appears; Enter and leaving it save, Escape leaves the name as it was.</summary>
    void NameShown(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true && sender is TextBox field) Dispatcher.BeginInvoke(() => { field.Focus(); field.SelectAll(); }, DispatcherPriority.Input);
    }

    void NameKey(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Enter or Key.Escape) || (sender as FrameworkElement)?.DataContext is not AssistantDraft draft) return;
        e.Handled = true;
        (e.Key == Key.Enter ? draft.SaveNameCommand : draft.CancelNameCommand).Execute(null);
    }

    void NameLeft(object sender, KeyboardFocusChangedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is AssistantDraft { IsNaming: true } draft) draft.SaveNameCommand.Execute(null);
    }

    /// <summary>The rows scroll by themselves; at their end, or when they all fit, the wheel moves the conversation.</summary>
    void RowsWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not ScrollViewer rows || (e.Delta > 0 ? rows.VerticalOffset > 0 : rows.VerticalOffset < rows.ScrollableHeight)) return;
        e.Handled = true;
        Messages.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent, Source = sender });
    }

    // ------------------------------------------------------------------ the permission menu

    void PressedSomewhere(object sender, MouseButtonEventArgs e)
    {
        if (_model is not { IsMenuOpen: true } model || ModeMenu.IsMouseOver || ModeButton.IsMouseOver) return;
        model.IsMenuOpen = false;
    }

    void MenuKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _model is { } model)
        {
            e.Handled = true;
            model.IsMenuOpen = false;
            ModeButton.Focus();
        }
        if (e.Key is Key.Down or Key.Up && Keyboard.FocusedElement is UIElement focused)
        {
            e.Handled = true;
            focused.MoveFocus(new TraversalRequest(e.Key == Key.Down ? FocusNavigationDirection.Down : FocusNavigationDirection.Up));
        }
    }

    // ------------------------------------------------------------------ the left edge (195)

    void GripPressed(object sender, MouseButtonEventArgs e)
    {
        if (_model is not { } model) return;
        e.Handled = true;
        if (e.ClickCount == 2)
        {
            Grip.ReleaseMouseCapture();
            model.ResetWidth();
            return;
        }
        Grip.Focus();
        // Measured from the right edge, which stays where it is while the panel grows.
        _pressedAt = e.GetPosition(this).X - ActualWidth;
        _pressedWidth = model.PanelWidth;
        if (Grip.CaptureMouse()) ShowWidth(e.GetPosition(Panel).Y);
    }

    void GripMoved(object sender, MouseEventArgs e)
    {
        if (!Grip.IsMouseCaptured || _model is not { } model) return;
        model.SetWidth(_pressedWidth + _pressedAt - (e.GetPosition(this).X - ActualWidth), keep: false);
        ShowWidth(e.GetPosition(Panel).Y);
    }

    void ShowWidth(double y)
    {
        GripLine.Visibility = WidthLabel.Visibility = Visibility.Visible;
        WidthLabel.Margin = new Thickness(-34, Math.Clamp(y + 18, 0, Math.Max(0, Panel.ActualHeight - 60)), 0, 0);
    }

    void GripReleased(object sender, MouseButtonEventArgs e)
    {
        if (Grip.IsMouseCaptured) Grip.ReleaseMouseCapture();
    }

    void GripLost(object sender, MouseEventArgs e)
    {
        if (GripLine.Visibility != Visibility.Visible) return;
        GripLine.Visibility = WidthLabel.Visibility = Visibility.Collapsed;
        if (_model is { } model) model.SetWidth(model.PanelWidth, keep: true);
    }

    void GripKey(object sender, KeyEventArgs e)
    {
        var step = e.Key switch { Key.Left => 20, Key.Right => -20, _ => 0 };
        if (step == 0 || _model is not { } model) return;
        e.Handled = true;
        model.SetWidth(model.PanelWidth + step, keep: true);
    }
}
