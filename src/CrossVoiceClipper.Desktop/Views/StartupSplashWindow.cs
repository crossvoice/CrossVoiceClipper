using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.Localization;
using Shape = System.Windows.Shapes;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>
/// The loading screen's window (screen 18 B, D59). Overlay's «shuffling layers» animation, with
/// Overlay's geometry and timing: every 1.2 s the live front layer leaves, the other two step
/// forward, the new front layer turns Clipper blue and draws Clipper's mark (the bars of the
/// sidebar logo), and the one that left comes back at the back. With Windows animations off,
/// the logo stays still.
/// </summary>
internal sealed class StartupSplashWindow : Window
{
    internal const double WidthDip = 300, HeightDip = 340;
    internal static readonly TimeSpan Cycle = TimeSpan.FromSeconds(3.6);
    // Layer phases when the window appears (back, middle, front): the logo, first shuffle after about 0.45 s.
    internal static readonly TimeSpan[] InitialPhases = [TimeSpan.FromSeconds(0.4), TimeSpan.FromSeconds(1.6), TimeSpan.FromSeconds(2.8)];

    // Screen 18 B colours. The live layer runs from a light tint of Clipper's accent through the
    // accent (Clipper.Accent) to Clipper.AccentStrong.
    static readonly Color Ink = Color.FromRgb(0x0A, 0x0A, 0x08), Glass = Color.FromRgb(0xEE, 0xF3, 0xFA), Text = Color.FromRgb(0xF2, 0xF6, 0xFC);
    static readonly Color Glow = Color.FromRgb(0x15, 0x20, 0x2E), Night = Color.FromRgb(0x0A, 0x0B, 0x0E);
    static readonly Color LiveLight = Color.FromRgb(0x7D, 0xB9, 0xFF), Accent = Color.FromRgb(0x58, 0xA6, 0xFF), AccentStrong = Color.FromRgb(0x36, 0x94, 0xFF);
    // Clipper's mark on a 128 x 104 layer: the sidebar logo's five bars (x, height), centred on y = 52.
    static readonly (double X, double Height)[] Bars = [(30, 4), (47, 36), (64, 58), (81, 27), (98, 9)];

    readonly bool _reducedMotion;
    readonly Canvas _stack = new() { Width = 200, Height = 186 };
    readonly TextBlock _message;
    readonly List<Storyboard> _cards = [];
    DispatcherTimer? _rotation;
    int[] _order = [];
    int _next;
    string _language = "en";
    bool _dismissing;

    internal StartupSplashWindow(bool reducedMotion)
    {
        _reducedMotion = reducedMotion;
        Title = "CrossVoice Clipper"; // product name, not translated
        Width = WidthDip; Height = HeightDip;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize; ShowInTaskbar = true; WindowStartupLocation = WindowStartupLocation.CenterScreen;
        UseLayoutRounding = true; SnapsToDevicePixels = true;
        AutomationProperties.SetAutomationId(this, "StartupSplash");

        _message = new TextBlock
        {
            FontFamily = new FontFamily(new Uri("pack://application:,,,/"), "./Fonts/#Noto Sans, Segoe UI"),
            FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = Frozen(new SolidColorBrush(Text)),
            TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, LineHeight = 20, LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
            Margin = new Thickness(22, 18, 22, 0), Height = 40, Opacity = 0, VerticalAlignment = VerticalAlignment.Top,
        };
        AutomationProperties.SetAutomationId(_message, "StartupSplashMessage");

        // The mark: a 200 x 186 design space shown at 150 x 140 DIP.
        for (var i = 0; i < 3; i++) _stack.Children.Add(Card(i));
        var mark = new Viewbox { Width = 150, Height = 140, Stretch = Stretch.Uniform, Child = _stack, HorizontalAlignment = HorizontalAlignment.Center };
        var content = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 6, 0, 0) };
        content.Children.Add(mark);
        content.Children.Add(_message);
        var background = new RadialGradientBrush(Glow, Night) { Center = new(0.5, 0), GradientOrigin = new(0.5, 0), RadiusX = 1.2, RadiusY = 0.7 };
        background.GradientStops[1].Offset = 0.62;
        Content = new Border
        {
            CornerRadius = new CornerRadius(12), Background = Frozen(background), BorderThickness = new Thickness(1),
            BorderBrush = Frozen(new SolidColorBrush(Color.FromArgb(0x29, Accent.R, Accent.G, Accent.B))), Child = content,
        };
    }

    internal string CurrentMessage => _message.Text;

    /// <summary>Starts the phrases in a random order, one every <see cref="StartupSplash.MessageInterval"/>.</summary>
    internal void StartMessages(string language)
    {
        if (_dismissing || _rotation is not null) return;
        UseLanguage(language);
        _order = Enumerable.Range(0, StartupSplash.MessageCount).ToArray();
        Random.Shared.Shuffle(_order);
        ShowNext(first: true);
        _rotation = new DispatcherTimer(DispatcherPriority.Normal, Dispatcher) { Interval = StartupSplash.MessageInterval };
        _rotation.Tick += (_, _) => ShowNext(first: false);
        _rotation.Start();
    }

    /// <summary>The next phrase is in this language.</summary>
    internal void UseLanguage(string language)
    {
        _language = language;
        _message.Language = XmlLanguage.GetLanguage(Loc.CultureFor(language).IetfLanguageTag);
    }

    void ShowNext(bool first)
    {
        if (_dismissing) return;
        var text = Loc.TextIn(StartupSplash.MessageKey(_order[_next++ % _order.Length]), _language);
        if (_reducedMotion) { _message.Text = text; _message.Opacity = 1; return; }
        if (first)
        {
            _message.Text = text;
            _message.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150)));
            return;
        }
        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(120));
        fade.Completed += (_, _) =>
        {
            if (_dismissing) return;
            _message.Text = text;
            _message.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(120)));
        };
        _message.BeginAnimation(OpacityProperty, fade);
    }

    internal void Dismiss(TimeSpan fade, IntPtr foregroundTo)
    {
        if (_dismissing) return;
        _dismissing = true;
        _rotation?.Stop();
        // Only while the loading screen is itself the foreground window: it never takes the
        // foreground from another application.
        if (foregroundTo != IntPtr.Zero && SplashNative.GetForegroundWindow() == new WindowInteropHelper(this).Handle)
            SplashNative.SetForegroundWindow(foregroundTo);
        if (fade <= TimeSpan.Zero) { Close(); return; }
        var animation = new DoubleAnimation(1, 0, fade);
        animation.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, animation);
    }

    protected override void OnClosed(EventArgs e)
    {
        _rotation?.Stop();
        foreach (var card in _cards) card.Stop(this);
        base.OnClosed(e);
    }

    /// <summary>Starts the shuffle at the initial phases (paused there with animations off).
    /// Called once, before Show.</summary>
    internal void StartAnimation()
    {
        for (var i = 0; i < _cards.Count; i++)
        {
            _cards[i].Begin(this, true);
            _cards[i].Seek(this, InitialPhases[i], TimeSeekOrigin.BeginTime);
            if (_reducedMotion) _cards[i].Pause(this);
        }
    }

    // One layer: its back look (a glass outline) and its front look (the blue live layer with
    // Clipper's mark) cross-fade as it moves. Its top-left corner starts at the back position.
    Canvas Card(int index)
    {
        var move = new TranslateTransform();
        var card = new Canvas { Width = 128, Height = 104, RenderTransform = move };
        Canvas.SetLeft(card, 14); Canvas.SetTop(card, 13);
        var glass = new LinearGradientBrush(Color.FromArgb(199, Glass.R, Glass.G, Glass.B), Color.FromArgb(56, Glass.R, Glass.G, Glass.B), new Point(0, 0), new Point(1, 1));
        var outline = new Shape.Rectangle
        {
            Width = 140, Height = 116, RadiusX = 24, RadiusY = 24, StrokeThickness = 12, Stroke = Frozen(glass),
            Fill = Frozen(new SolidColorBrush(Color.FromArgb(10, Glass.R, Glass.G, Glass.B))),
        };
        Canvas.SetLeft(outline, -6); Canvas.SetTop(outline, -6);
        var live = new Canvas { Width = 128, Height = 104, Opacity = 0 };
        var shadow = new Shape.Rectangle { Width = 124, Height = 100, RadiusX = 26, RadiusY = 26, Fill = Brushes.Black, Opacity = 0.45, Effect = new BlurEffect { Radius = 18 } };
        Canvas.SetLeft(shadow, 4); Canvas.SetTop(shadow, 10);
        var blue = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(1, 1) };
        blue.GradientStops.Add(new(LiveLight, 0)); blue.GradientStops.Add(new(Accent, 0.5)); blue.GradientStops.Add(new(AccentStrong, 1));
        var face = new Shape.Rectangle { Width = 128, Height = 104, RadiusX = 26, RadiusY = 26, Fill = Frozen(blue) };
        var edge = new Shape.Rectangle { Width = 128, Height = 104, RadiusX = 25, RadiusY = 25, StrokeThickness = 2, Stroke = Frozen(new SolidColorBrush(Color.FromArgb(46, 255, 255, 255))) };
        var bars = new GeometryGroup();
        foreach (var (x, height) in Bars) bars.Children.Add(new LineGeometry(new Point(x, 52 - height / 2), new Point(x, 52 + height / 2)));
        var reveal = new RectangleGeometry(new Rect(0, 0, 12, 104));
        var markPath = new Shape.Path
        {
            Data = bars, Stroke = Frozen(new SolidColorBrush(Ink)), StrokeThickness = 10,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Clip = reveal,
        };
        live.Children.Add(shadow); live.Children.Add(face); live.Children.Add(edge); live.Children.Add(markPath);
        card.Children.Add(outline); card.Children.Add(live);

        var name = "SplashCard" + index;
        NameScope.SetNameScope(this, NameScope.GetNameScope(this) ?? new NameScope());
        RegisterName(name, card); RegisterName(name + "Move", move); RegisterName(name + "Outline", outline); RegisterName(name + "Live", live); RegisterName(name + "Reveal", reveal);
        var story = new Storyboard { Duration = Cycle, RepeatBehavior = RepeatBehavior.Forever };
        story.Children.Add(Keys(name + "Move", TranslateTransform.XProperty, (0.0, 0, null), (0.9, 0, null), (1.2, 24, Step), (2.1, 24, null), (2.4, 48, Step),
            (3.24, 48, null), (3.49, 68, Leave), (3.495, -20, Jump), (3.6, 0, Arrive)));
        story.Children.Add(Keys(name + "Move", TranslateTransform.YProperty, (0.0, 0, null), (0.9, 0, null), (1.2, 30, Step), (2.1, 30, null), (2.4, 60, Step),
            (3.24, 60, null), (3.49, 84, Leave), (3.495, -25, Jump), (3.6, 0, Arrive)));
        story.Children.Add(Keys(name, OpacityProperty, (0.0, 1, null), (3.24, 1, null), (3.49, 0, null), (3.495, 0, Jump), (3.6, 1, null)));
        story.Children.Add(Keys(name + "Outline", OpacityProperty, (0.0, 1, Jump), (2.1, 1, null), (2.4, 0, null), (3.495, 1, Jump)));
        story.Children.Add(Keys(name + "Live", OpacityProperty, (0.0, 0, Jump), (2.1, 0, null), (2.4, 1, null), (3.495, 0, Jump)));
        var z = new Int32AnimationUsingKeyFrames();
        foreach (var (time, value) in new[] { (0.0, 1), (0.9, 2), (2.1, 3), (3.24, 4), (3.495, 0) })
            z.KeyFrames.Add(new DiscreteInt32KeyFrame(value, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(time))));
        Storyboard.SetTargetName(z, name); Storyboard.SetTargetProperty(z, new PropertyPath(Panel.ZIndexProperty));
        story.Children.Add(z);
        var draw = new RectAnimationUsingKeyFrames();
        draw.KeyFrames.Add(new DiscreteRectKeyFrame(new Rect(0, 0, 12, 104), KeyTime.FromTimeSpan(TimeSpan.Zero)));
        draw.KeyFrames.Add(new DiscreteRectKeyFrame(new Rect(0, 0, 12, 104), KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2.3))));
        draw.KeyFrames.Add(new SplineRectKeyFrame(new Rect(0, 0, 116, 104), KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2.74)), Spline(0.2, 0.6, 0.35, 1)));
        draw.KeyFrames.Add(new DiscreteRectKeyFrame(new Rect(0, 0, 12, 104), KeyTime.FromTimeSpan(TimeSpan.FromSeconds(3.495))));
        Storyboard.SetTargetName(draw, name + "Reveal"); Storyboard.SetTargetProperty(draw, new PropertyPath(RectangleGeometry.RectProperty));
        story.Children.Add(draw);
        Timeline.SetDesiredFrameRate(story, 60);
        _cards.Add(story);
        return card;
    }

    // Frozen, so any UI thread may use them; Jump only marks a discrete key frame.
    static readonly KeySpline Step = Spline(0.5, 0, 0.2, 1), Leave = Spline(0.4, 0, 1, 1), Arrive = Spline(0.2, 0.8, 0.2, 1), Jump = Spline(0, 0, 0, 0);

    static KeySpline Spline(double x1, double y1, double x2, double y2)
    {
        var spline = new KeySpline(x1, y1, x2, y2);
        spline.Freeze();
        return spline;
    }

    static T Frozen<T>(T freezable) where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }

    static DoubleAnimationUsingKeyFrames Keys(string target, DependencyProperty property, params (double Time, double Value, KeySpline? Ease)[] keys)
    {
        var animation = new DoubleAnimationUsingKeyFrames();
        foreach (var (time, value, ease) in keys)
        {
            var at = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(time));
            animation.KeyFrames.Add(ReferenceEquals(ease, Jump) ? new DiscreteDoubleKeyFrame(value, at)
                : ease is null ? new LinearDoubleKeyFrame(value, at) : new SplineDoubleKeyFrame(value, at, ease));
        }
        Storyboard.SetTargetName(animation, target);
        Storyboard.SetTargetProperty(animation, new PropertyPath(property));
        return animation;
    }
}
