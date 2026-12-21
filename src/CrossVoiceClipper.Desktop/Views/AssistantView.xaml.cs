using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.ViewModels;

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
        // M6.1: a list or a longer text pasted goes apart from what I write.
        DataObject.AddPastingHandler(Question, (_, e) =>
        {
            if (e.SourceDataObject.GetData(DataFormats.UnicodeText) is string text && _model?.Paste(text) == true) e.CancelCommand();
        });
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
