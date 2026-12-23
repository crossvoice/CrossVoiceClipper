using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace CrossVoiceClipper.Desktop.Ui;

/// <summary>A stroke icon drawn in a 24 × 24 box, as in the mockups' icon set.</summary>
public sealed class Icon : Control
{
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(nameof(Data), typeof(Geometry), typeof(Icon));
    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(nameof(Size), typeof(double), typeof(Icon), new PropertyMetadata(16.0));
    public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(nameof(Thickness), typeof(double), typeof(Icon), new PropertyMetadata(1.8));

    public Geometry? Data { get => (Geometry?)GetValue(DataProperty); set => SetValue(DataProperty, value); }
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    public double Thickness { get => (double)GetValue(ThicknessProperty); set => SetValue(ThicknessProperty, value); }
}

/// <summary>A button that unfolds something below it and folds it again, and tells a screen reader which of the two it is.</summary>
public sealed class FoldButton : Button
{
    public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(nameof(IsOpen), typeof(bool), typeof(FoldButton), new PropertyMetadata(false, (d, e) =>
        (UIElementAutomationPeer.FromElement((UIElement)d) as Peer)?.RaisePropertyChangedEvent(ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty, State(!(bool)e.NewValue), State((bool)e.NewValue))));

    public bool IsOpen { get => (bool)GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }

    static ExpandCollapseState State(bool open) => open ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed class Peer(FoldButton owner) : ButtonAutomationPeer(owner), IExpandCollapseProvider
    {
        public override object GetPattern(PatternInterface pattern) => pattern == PatternInterface.ExpandCollapse ? this : base.GetPattern(pattern);
        public ExpandCollapseState ExpandCollapseState => State(owner.IsOpen);
        public void Expand() { if (!owner.IsOpen) owner.Command?.Execute(null); }
        public void Collapse() { if (owner.IsOpen) owner.Command?.Execute(null); }
    }
}

/// <summary>Project cover: initials over a gradient, like Overlay's Profile covers.</summary>
public sealed class Cover : Control
{
    public static readonly DependencyProperty InitialsProperty = DependencyProperty.Register(nameof(Initials), typeof(string), typeof(Cover));
    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(nameof(Size), typeof(double), typeof(Cover), new PropertyMetadata(96.0, OnSize));
    public static readonly DependencyProperty RadiusProperty = DependencyProperty.Register(nameof(Radius), typeof(CornerRadius), typeof(Cover), new PropertyMetadata(new CornerRadius(4)));

    static readonly DependencyPropertyKey HasImageKey = DependencyProperty.RegisterReadOnly(nameof(HasImage), typeof(bool), typeof(Cover), new PropertyMetadata(false));
    public static readonly DependencyProperty HasImageProperty = HasImageKey.DependencyProperty;
    /// <summary>D254 (183 A): the project's cover, in place of the initials; null shows them.</summary>
    public static readonly DependencyProperty ImageProperty = DependencyProperty.Register(nameof(Image), typeof(ImageSource), typeof(Cover),
        new PropertyMetadata(null, (d, e) => d.SetValue(HasImageKey, e.NewValue is not null)));

    public string? Initials { get => (string?)GetValue(InitialsProperty); set => SetValue(InitialsProperty, value); }
    public ImageSource? Image { get => (ImageSource?)GetValue(ImageProperty); set => SetValue(ImageProperty, value); }
    public bool HasImage => (bool)GetValue(HasImageProperty);
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    public CornerRadius Radius { get => (CornerRadius)GetValue(RadiusProperty); set => SetValue(RadiusProperty, value); }

    public Cover() => Apply(this, Size);

    static void OnSize(DependencyObject d, DependencyPropertyChangedEventArgs e) => Apply((Cover)d, (double)e.NewValue);

    static void Apply(Cover cover, double size)
    {
        // Sizes and padding of the visual system: 96, 64 and 40 px.
        cover.FontSize = size >= 90 ? 34 : size >= 60 ? 24 : 15;
        cover.Padding = size >= 90 ? new Thickness(10, 0, 10, 6) : size >= 60 ? new Thickness(7, 0, 7, 4) : new Thickness(5, 0, 5, 2);
        cover.Radius = new CornerRadius(size >= 60 ? 4 : 3);
    }
}

public enum PillKind { Neutral, Ok, Warn, Err, Info }

/// <summary>A status pill: one color per meaning (visual system §6).</summary>
public sealed class Pill : Control
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(nameof(Text), typeof(string), typeof(Pill));
    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(nameof(Kind), typeof(PillKind), typeof(Pill));

    public string? Text { get => (string?)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    public PillKind Kind { get => (PillKind)GetValue(KindProperty); set => SetValue(KindProperty, value); }
}

/// <summary>Placeholder text and the invalid state for text fields.</summary>
public static class Hint
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached("Text", typeof(string), typeof(Hint), new FrameworkPropertyMetadata(null));
    public static readonly DependencyProperty InvalidProperty = DependencyProperty.RegisterAttached("Invalid", typeof(bool), typeof(Hint), new FrameworkPropertyMetadata(false));

    public static string? GetText(DependencyObject d) => (string?)d.GetValue(TextProperty);
    public static void SetText(DependencyObject d, string? value) => d.SetValue(TextProperty, value);
    public static bool GetInvalid(DependencyObject d) => (bool)d.GetValue(InvalidProperty);
    public static void SetInvalid(DependencyObject d, bool value) => d.SetValue(InvalidProperty, value);
}

/// <summary>Marks the sidebar entry of the current section.</summary>
public static class Nav
{
    public static readonly DependencyProperty SelectedProperty = DependencyProperty.RegisterAttached("Selected", typeof(bool), typeof(Nav), new FrameworkPropertyMetadata(false));
    public static bool GetSelected(DependencyObject d) => (bool)d.GetValue(SelectedProperty);
    public static void SetSelected(DependencyObject d, bool value) => d.SetValue(SelectedProperty, value);
}

/// <summary>A project tab's count badge (S4: «Fuentes 2», «Voces 4»), in the warning color when
/// the tab needs attention. An empty text hides it.</summary>
/// <summary>The vertical window (240 B): a narrow table, whose rows put their state under their words instead of in a column of their own.
/// Inherited by everything inside the element it is set on.</summary>
public static class NarrowTable
{
    public static readonly DependencyProperty OnProperty = DependencyProperty.RegisterAttached("On", typeof(bool), typeof(NarrowTable),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    public static bool GetOn(DependencyObject d) => (bool)d.GetValue(OnProperty);
    public static void SetOn(DependencyObject d, bool value) => d.SetValue(OnProperty, value);
}

public static class TabBadge
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached("Text", typeof(string), typeof(TabBadge), new FrameworkPropertyMetadata(null));
    public static readonly DependencyProperty WarnProperty = DependencyProperty.RegisterAttached("Warn", typeof(bool), typeof(TabBadge), new FrameworkPropertyMetadata(false));

    public static string? GetText(DependencyObject d) => (string?)d.GetValue(TextProperty);
    public static void SetText(DependencyObject d, string? value) => d.SetValue(TextProperty, value);
    public static bool GetWarn(DependencyObject d) => (bool)d.GetValue(WarnProperty);
    public static void SetWarn(DependencyObject d, bool value) => d.SetValue(WarnProperty, value);
}

/// <summary>Moves the keyboard focus to an element when its value turns true, such as a name field
/// that appears in place of a button (S4: «+ Otro personaje»).</summary>
public static class FocusWhen
{
    public static readonly DependencyProperty ActiveProperty = DependencyProperty.RegisterAttached("Active", typeof(bool), typeof(FocusWhen),
        new FrameworkPropertyMetadata(false, OnActive));

    public static bool GetActive(DependencyObject d) => (bool)d.GetValue(ActiveProperty);
    public static void SetActive(DependencyObject d, bool value) => d.SetValue(ActiveProperty, value);

    static void OnActive(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is not true || d is not UIElement element) return;
        // After the layout pass that makes it visible.
        element.Dispatcher.BeginInvoke(() =>
        {
            element.Focus();
            (element as TextBox)?.SelectAll();
        }, System.Windows.Threading.DispatcherPriority.Input);
    }
}

public static class Converters
{
    public static readonly IValueConverter NotEmptyToVisible = new Lambda(v => v is string s && s.Length > 0 || v is int i && i > 0 ? Visibility.Visible : Visibility.Collapsed);
    public static readonly IValueConverter ZeroToVisible = new Lambda(v => v is 0 ? Visibility.Visible : Visibility.Collapsed);
    public static readonly IValueConverter TrueToVisible = new Lambda(v => v is true ? Visibility.Visible : Visibility.Collapsed);
    public static readonly IValueConverter FalseToVisible = new Lambda(v => v is true ? Visibility.Collapsed : Visibility.Visible);
    public static readonly IValueConverter NotNullToVisible = new Lambda(v => v is null ? Visibility.Collapsed : Visibility.Visible);
    public static readonly IValueConverter NullToVisible = new Lambda(v => v is null ? Visibility.Visible : Visibility.Collapsed);
    /// <summary>What the Library's clip editor shows from its top to its decision, without the waveform.</summary>
    const double EditorRows = 314;
    /// <summary>D254 (182 B): the clip editor's waveform gives height back in a low window, so the decision under it stays in sight. The
    /// value is the height the editor shows.</summary>
    public static readonly IValueConverter EditorWaveHeight = new Lambda(v => v is double shown && shown > 0 ? Math.Clamp(shown - EditorRows, 84, 132) : 132.0);
    /// <summary>D254 (182 B): how high the grid under the clip editor may be, of the height both share: what the editor does not need to show
    /// its decision, never more than 45 % nor less than its title and two rows; it scrolls past that.</summary>
    public static readonly IValueConverter CategoryGridHeight = new Lambda(v => v is double side && side > 0 ? Math.Max(110, Math.Min(side * 0.45, side - EditorRows - 132 - 44)) : 110.0);
    /// <summary>D254 (182 B): the grid's columns for its width, wide enough for a category's name and its count.</summary>
    public static readonly IValueConverter CategoryGridColumns = new Lambda(v => v is double width ? Math.Clamp((int)(width / 132), 2, 8) : 4);
    /// <summary>M6.1: how high a draft's rows go before they scroll by themselves, from the height of the conversation.</summary>
    public static readonly IValueConverter DraftRowsHeight = new Lambda(v => v is double shown && shown > 0 ? Math.Max(320, shown * 0.72) : 320d);
    /// <summary>Under this width a draft's definitions go under their names, and its fields in one column.</summary>
    const double DraftNarrow = 520;
    public static readonly IValueConverter DraftIsNarrow = new Lambda(v => v is double width && width > 0 && width < DraftNarrow);
    /// <summary>Half of an open row for each side of its fields, or all of it when it is narrow.</summary>
    public static readonly IValueConverter DraftHalf = new Lambda(v => v is double width && width > 40 ? width < DraftNarrow ? width : Math.Floor((width - 14) / 2) : 200d);
    /// <summary>The three kinds need so much; the name has the rest of its line.</summary>
    const double DraftKinds = 292;
    public static readonly IValueConverter DraftKind = new Lambda(v => v is double width && width > 40 ? width < DraftNarrow ? width : DraftKinds : 200d);
    public static readonly IValueConverter DraftName = new Lambda(v => v is double width && width > 40 ? width < DraftNarrow ? width : width - 14 - DraftKinds : 200d);
    public static readonly IValueConverter Not = new Lambda(v => v is not true);
    /// <summary>N2 (163 A): a width's 16:9 height, for the video frame of «Vídeo del momento».</summary>
    public static readonly IValueConverter SixteenByNine = new Lambda(v => v is double width && width > 0 ? width * 9 / 16 : 180.0);
    /// <summary>M2: a row of a list with a scroll bar of its own reaches under that bar (14 px wide), so its columns line up with the rows
    /// around the list (a folder's files in Fuentes).</summary>
    public static readonly IValueConverter UnderScrollBar = new Lambda(v => v is Visibility.Visible ? new Thickness(0, 0, -14, 0) : new Thickness(0));

    /// <summary>D224: a card's answer button, hidden while «+ Otro personaje» is a name field (values: IsAdd, IsNaming).</summary>
    public static readonly IMultiValueConverter DeckAnswerVisible = new MultiLambda(v => v is [true, true] ? Visibility.Collapsed : Visibility.Visible);
    /// <summary>D224: the name field in place of «+ Otro personaje» while naming (values: IsAdd, IsNaming).</summary>
    public static readonly IMultiValueConverter DeckNameVisible = new MultiLambda(v => v is [true, true] ? Visibility.Visible : Visibility.Collapsed);

    sealed class MultiLambda(Func<object?[], object> convert) : IMultiValueConverter
    {
        public object Convert(object?[] values, Type targetType, object? parameter, CultureInfo culture) => convert(values);
        public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture) => [];
    }

    sealed class Lambda(Func<object?, object> convert) : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => convert(value);
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
    }
}
