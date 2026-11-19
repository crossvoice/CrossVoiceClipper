using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace CrossVoiceClipper.Desktop.Ui;

/// <summary>The waveform of screen 43 A: the copy's loudness as bars, a range with blue edges to
/// drag, the playhead, and a click to move the playhead. Times are milliseconds.</summary>
public sealed class Waveform : FrameworkElement
{
    const double HandleGrab = 9;

    public static readonly DependencyProperty PeaksProperty = DependencyProperty.Register(nameof(Peaks), typeof(IReadOnlyList<float>), typeof(Waveform),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty DurationProperty = DependencyProperty.Register(nameof(Duration), typeof(long), typeof(Waveform),
        new FrameworkPropertyMetadata(0L, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty RangeStartProperty = DependencyProperty.Register(nameof(RangeStart), typeof(long), typeof(Waveform),
        new FrameworkPropertyMetadata(0L, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));
    public static readonly DependencyProperty RangeEndProperty = DependencyProperty.Register(nameof(RangeEnd), typeof(long), typeof(Waveform),
        new FrameworkPropertyMetadata(0L, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));
    public static readonly DependencyProperty ShowRangeProperty = DependencyProperty.Register(nameof(ShowRange), typeof(bool), typeof(Waveform),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty PositionProperty = DependencyProperty.Register(nameof(Position), typeof(long), typeof(Waveform),
        new FrameworkPropertyMetadata(0L, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public IReadOnlyList<float>? Peaks { get => (IReadOnlyList<float>?)GetValue(PeaksProperty); set => SetValue(PeaksProperty, value); }
    public long Duration { get => (long)GetValue(DurationProperty); set => SetValue(DurationProperty, value); }
    public long RangeStart { get => (long)GetValue(RangeStartProperty); set => SetValue(RangeStartProperty, value); }
    public long RangeEnd { get => (long)GetValue(RangeEndProperty); set => SetValue(RangeEndProperty, value); }
    public bool ShowRange { get => (bool)GetValue(ShowRangeProperty); set => SetValue(ShowRangeProperty, value); }
    public long Position { get => (long)GetValue(PositionProperty); set => SetValue(PositionProperty, value); }

    enum Drag { None, Start, End }
    Drag _drag;

    public Waveform()
    {
        Focusable = true;
        Cursor = Cursors.Hand;
        ClipToBounds = true;
    }

    Brush Res(string key, Brush fallback) => TryFindResource(key) as Brush ?? fallback;

    double X(long ms) => Duration <= 0 ? 0 : ActualWidth * Math.Clamp(ms / (double)Duration, 0, 1);
    long Ms(double x) => Duration <= 0 ? 0 : (long)Math.Round(Math.Clamp(x / Math.Max(1, ActualWidth), 0, 1) * Duration);

    protected override void OnRender(DrawingContext dc)
    {
        var width = ActualWidth;
        var height = ActualHeight;
        var accent = Res("Clipper.Accent", Brushes.DodgerBlue);
        var dim = new SolidColorBrush(Color.FromRgb(0x3C, 0x4B, 0x5E));
        dim.Freeze();
        dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(0x0D, 0x16, 0x21)), new Pen(Res("Clipper.Border", Brushes.Gray), 1), new Rect(0, 0, width, height), 6, 6);
        var peaks = Peaks;
        double a = ShowRange ? X(RangeStart) : 0, b = ShowRange ? X(RangeEnd) : width;
        if (peaks is { Count: > 0 })
        {
            var bars = Math.Max(40, (int)(width / 4));
            var step = width / bars;
            var mid = height / 2;
            for (var i = 0; i < bars; i++)
            {
                var from = (int)((long)i * peaks.Count / bars);
                var to = Math.Max(from + 1, (int)((long)(i + 1) * peaks.Count / bars));
                float top = 0;
                for (var j = from; j < to && j < peaks.Count; j++) top = Math.Max(top, peaks[j]);
                var h = Math.Max(1.5, (height * 0.42) * top);
                var x = i * step;
                var inside = x + step / 2 >= a && x + step / 2 <= b;
                dc.DrawRoundedRectangle(inside ? accent : dim, null, new Rect(x + step * 0.2, mid - h, Math.Max(1.2, step * 0.55), 2 * h), 1, 1);
            }
        }
        if (ShowRange)
        {
            var veil = accent.Clone();
            veil.Opacity = 0.10;
            veil.Freeze();
            dc.DrawRectangle(veil, null, new Rect(a, 0, Math.Max(0, b - a), height));
            foreach (var x in new[] { a, b })
            {
                dc.DrawRoundedRectangle(accent, null, new Rect(x - 2, 0, 4, height), 2, 2);
                dc.DrawRoundedRectangle(accent, null, new Rect(x - 5, height / 2 - 11, 10, 22), 3, 3);
            }
        }
        if (Duration > 0)
        {
            var p = X(Position);
            dc.DrawLine(new Pen(Res("Clipper.Text", Brushes.White), 2), new Point(p, 0), new Point(p, height));
        }
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        Focus();
        var x = e.GetPosition(this).X;
        _drag = ShowRange && Math.Abs(x - X(RangeStart)) <= HandleGrab ? Drag.Start
            : ShowRange && Math.Abs(x - X(RangeEnd)) <= HandleGrab ? Drag.End
            : Drag.None;
        if (_drag == Drag.None) Position = Ms(x);
        else CaptureMouse();
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var x = e.GetPosition(this).X;
        if (_drag == Drag.None)
        {
            Cursor = ShowRange && (Math.Abs(x - X(RangeStart)) <= HandleGrab || Math.Abs(x - X(RangeEnd)) <= HandleGrab) ? Cursors.SizeWE : Cursors.Hand;
            return;
        }
        if (_drag == Drag.Start) RangeStart = Math.Min(Ms(x), RangeEnd);
        else RangeEnd = Math.Max(Ms(x), RangeStart);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        _drag = Drag.None;
        ReleaseMouseCapture();
    }

    /// <summary>Alt+Tab or a dialog takes the mouse away: the drag ends there.</summary>
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        _drag = Drag.None;
    }
}
