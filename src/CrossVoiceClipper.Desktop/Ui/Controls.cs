using System.Globalization;
using System.Windows;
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

/// <summary>Project cover: initials over a gradient, like Overlay's Profile covers.</summary>
public sealed class Cover : Control
{
    public static readonly DependencyProperty InitialsProperty = DependencyProperty.Register(nameof(Initials), typeof(string), typeof(Cover));
    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(nameof(Size), typeof(double), typeof(Cover), new PropertyMetadata(96.0, OnSize));
    public static readonly DependencyProperty RadiusProperty = DependencyProperty.Register(nameof(Radius), typeof(CornerRadius), typeof(Cover), new PropertyMetadata(new CornerRadius(4)));

    public string? Initials { get => (string?)GetValue(InitialsProperty); set => SetValue(InitialsProperty, value); }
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
    public static readonly IValueConverter TrueToVisible = new Lambda(v => v is true ? Visibility.Visible : Visibility.Collapsed);
    public static readonly IValueConverter FalseToVisible = new Lambda(v => v is true ? Visibility.Collapsed : Visibility.Visible);
    public static readonly IValueConverter NotNullToVisible = new Lambda(v => v is null ? Visibility.Collapsed : Visibility.Visible);
    public static readonly IValueConverter NullToVisible = new Lambda(v => v is null ? Visibility.Visible : Visibility.Collapsed);
    public static readonly IValueConverter Not = new Lambda(v => v is not true);
    /// <summary>N2 (163 A): a width's 16:9 height, for the video frame of «Vídeo del momento».</summary>
    public static readonly IValueConverter SixteenByNine = new Lambda(v => v is double width && width > 0 ? width * 9 / 16 : 180.0);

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
