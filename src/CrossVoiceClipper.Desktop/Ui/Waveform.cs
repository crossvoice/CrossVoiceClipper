using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace CrossVoiceClipper.Desktop.Ui;

/// <summary>The waveform of screen 43 A: the copy's loudness as bars, a range with blue edges to
/// drag, the playhead, and a click to move the playhead. Times are milliseconds. S7 (71 A, 72) adds the
/// clip editor's marks: the original edges as dashed lines, cut marks to drag (a right click removes one), a
/// shortest and longest range, and a ruler in seconds from <see cref="Origin"/>. N2 (156 A) adds a composed line's joins: dashed
/// lines between its pieces, the pieces' bars in alternating blue and teal, and each piece's words under it.</summary>
public sealed class Waveform : FrameworkElement
{
    const double HandleGrab = 9;
    /// <summary>How far the pointer moves, pressed on an edge or a mark, before that is a drag; less is a click that puts the playhead on it
    /// (Windows' own drag distance, and the web client's).</summary>
    public const double DragStart = 4;
    const double RulerHeight = 18;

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
    // S7: the editor's marks.
    public static readonly DependencyProperty OriginalStartProperty = DependencyProperty.Register(nameof(OriginalStart), typeof(long), typeof(Waveform),
        new FrameworkPropertyMetadata(-1L, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty OriginalEndProperty = DependencyProperty.Register(nameof(OriginalEnd), typeof(long), typeof(Waveform),
        new FrameworkPropertyMetadata(-1L, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty CutsProperty = DependencyProperty.Register(nameof(Cuts), typeof(IReadOnlyList<long>), typeof(Waveform),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));
    public static readonly DependencyProperty MinRangeProperty = DependencyProperty.Register(nameof(MinRange), typeof(long), typeof(Waveform),
        new FrameworkPropertyMetadata(0L));
    public static readonly DependencyProperty MaxRangeProperty = DependencyProperty.Register(nameof(MaxRange), typeof(long), typeof(Waveform),
        new FrameworkPropertyMetadata(long.MaxValue));
    public static readonly DependencyProperty OriginProperty = DependencyProperty.Register(nameof(Origin), typeof(long), typeof(Waveform),
        new FrameworkPropertyMetadata(-1L, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty JoinsProperty = DependencyProperty.Register(nameof(Joins), typeof(IReadOnlyList<long>), typeof(Waveform),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty LabelsProperty = DependencyProperty.Register(nameof(Labels), typeof(IReadOnlyList<string>), typeof(Waveform),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty RangeCommittedCommandProperty = DependencyProperty.Register(nameof(RangeCommittedCommand), typeof(ICommand), typeof(Waveform),
        new FrameworkPropertyMetadata(null));

    public IReadOnlyList<float>? Peaks { get => (IReadOnlyList<float>?)GetValue(PeaksProperty); set => SetValue(PeaksProperty, value); }
    public long Duration { get => (long)GetValue(DurationProperty); set => SetValue(DurationProperty, value); }
    public long RangeStart { get => (long)GetValue(RangeStartProperty); set => SetValue(RangeStartProperty, value); }
    public long RangeEnd { get => (long)GetValue(RangeEndProperty); set => SetValue(RangeEndProperty, value); }
    public bool ShowRange { get => (bool)GetValue(ShowRangeProperty); set => SetValue(ShowRangeProperty, value); }
    public long Position { get => (long)GetValue(PositionProperty); set => SetValue(PositionProperty, value); }
    /// <summary>Where the clip's edges were before editing (dashed lines); -1 hides them.</summary>
    public long OriginalStart { get => (long)GetValue(OriginalStartProperty); set => SetValue(OriginalStartProperty, value); }
    public long OriginalEnd { get => (long)GetValue(OriginalEndProperty); set => SetValue(OriginalEndProperty, value); }
    /// <summary>Cut marks inside the range; dragging one sets a new list, a right click removes it.</summary>
    public IReadOnlyList<long>? Cuts { get => (IReadOnlyList<long>?)GetValue(CutsProperty); set => SetValue(CutsProperty, value); }
    /// <summary>The shortest piece between edges and marks, and the longest range (D19).</summary>
    public long MinRange { get => (long)GetValue(MinRangeProperty); set => SetValue(MinRangeProperty, value); }
    public long MaxRange { get => (long)GetValue(MaxRangeProperty); set => SetValue(MaxRangeProperty, value); }
    /// <summary>Where the ruler's 0,0 is (the clip's original start); -1 draws no ruler.</summary>
    public long Origin { get => (long)GetValue(OriginProperty); set => SetValue(OriginProperty, value); }
    /// <summary>N2: where a composed line's pieces meet; with them the bars alternate blue and teal.</summary>
    public IReadOnlyList<long>? Joins { get => (IReadOnlyList<long>?)GetValue(JoinsProperty); set => SetValue(JoinsProperty, value); }
    /// <summary>N2: each piece's words, under it.</summary>
    public IReadOnlyList<string>? Labels { get => (IReadOnlyList<string>?)GetValue(LabelsProperty); set => SetValue(LabelsProperty, value); }
    /// <summary>N2 (162 C): run when a drag of an edge ends (the mouse is released or taken away), so a composed piece is montaged once
    /// per drag, not on every move. Unset, nothing changes.</summary>
    public ICommand? RangeCommittedCommand { get => (ICommand?)GetValue(RangeCommittedCommandProperty); set => SetValue(RangeCommittedCommandProperty, value); }

    enum Drag { None, Start, End, Cut }
    // What the press holds, and what is being dragged once the pointer has moved DragStart from where it was pressed.
    Drag _held;
    Drag _drag;
    int _cut;
    double _pressX;

    public Waveform()
    {
        // I3: time runs left to right in every language, as in every audio editor.
        FlowDirection = FlowDirection.LeftToRight;
        Focusable = true;
        Cursor = Cursors.Hand;
        ClipToBounds = true;
    }

    Brush Res(string key, Brush fallback) => TryFindResource(key) as Brush ?? fallback;

    bool Ruler => Origin >= 0;
    bool HasLabels => Labels is { Count: > 0 };
    double BarsHeight => Math.Max(10, ActualHeight - (Ruler || HasLabels ? RulerHeight : 0));
    double X(long ms) => Duration <= 0 ? 0 : ActualWidth * Math.Clamp(ms / (double)Duration, 0, 1);
    long Ms(double x) => Duration <= 0 ? 0 : (long)Math.Round(Math.Clamp(x / Math.Max(1, ActualWidth), 0, 1) * Duration);

    protected override void OnRender(DrawingContext dc)
    {
        var width = ActualWidth;
        var height = BarsHeight;
        var accent = Res("Clipper.Accent", Brushes.DodgerBlue);
        var teal = Res("Clipper.Teal", Brushes.Turquoise);
        var joins = Joins ?? [];
        var dim = new SolidColorBrush(Color.FromRgb(0x3C, 0x4B, 0x5E));
        dim.Freeze();
        dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(0x0D, 0x16, 0x21)), new Pen(Res("Clipper.Border", Brushes.Gray), 1), new Rect(0, 0, width, ActualHeight), 6, 6);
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
                var piece = joins.Count(j => X(j) < x + step / 2);
                dc.DrawRoundedRectangle(!inside ? dim : piece % 2 == 1 ? teal : accent, null, new Rect(x + step * 0.2, mid - h, Math.Max(1.2, step * 0.55), 2 * h), 1, 1);
            }
        }
        var secondary = Res("Clipper.Secondary", Brushes.Gray);
        if (OriginalStart >= 0 && OriginalEnd >= 0 && (OriginalStart != RangeStart || OriginalEnd != RangeEnd))
        {
            var dashed = new Pen(secondary, 1) { DashStyle = new DashStyle([3, 4], 0) };
            dashed.Freeze();
            foreach (var x in new[] { X(OriginalStart), X(OriginalEnd) }) dc.DrawLine(dashed, new Point(x, 0), new Point(x, height));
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
        if (Cuts is { Count: > 0 } cuts)
        {
            var warning = Res("Clipper.Warning", Brushes.Goldenrod);
            var pen = new Pen(warning, 2) { DashStyle = new DashStyle([2.5, 2], 0) };
            pen.Freeze();
            foreach (var cut in cuts)
            {
                var x = X(cut);
                dc.DrawLine(pen, new Point(x, 0), new Point(x, height));
                dc.DrawEllipse(warning, null, new Point(x, 9), 7, 7);
            }
        }
        if (joins.Count > 0)
        {
            var dashed = new Pen(secondary, 1) { DashStyle = new DashStyle([3, 4], 0) };
            dashed.Freeze();
            foreach (var join in joins) dc.DrawLine(dashed, new Point(X(join), 4), new Point(X(join), height - 4));
        }
        if (HasLabels && Duration > 0) DrawLabels(dc, width, height, secondary, joins);
        // A negative position hides the playhead (a composed piece's edges while it is not playing).
        if (Duration > 0 && Position >= 0)
        {
            var p = X(Position);
            dc.DrawLine(new Pen(Res("Clipper.Text", Brushes.White), 2), new Point(p, 0), new Point(p, height));
        }
        if (Ruler && Duration > 0) DrawRuler(dc, width, height, secondary);
    }

    /// <summary>Seconds from the original start, every 0,5, 1 or 2 s depending on how much is shown.</summary>
    void DrawRuler(DrawingContext dc, double width, double top, Brush brush)
    {
        var step = Duration <= 5000 ? 500L : Duration <= 9000 ? 1000L : Duration <= 30_000 ? 2000L : 5000L;
        var first = (long)Math.Ceiling(-Origin / (double)step) * step;
        var culture = Localization.Loc.Instance.Culture;
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var typeface = new Typeface("Noto Sans");
        for (var rel = first; rel + Origin <= Duration; rel += step)
        {
            var x = X(rel + Origin);
            var text = rel == 0 ? "0" : (rel / 1000.0).ToString("+0.0;-0.0", culture);
            var formatted = new FormattedText(text, culture, FlowDirection.LeftToRight, typeface, 11, brush, dpi);
            var left = Math.Clamp(x - formatted.Width / 2, 2, Math.Max(2, width - formatted.Width - 2));
            dc.DrawText(formatted, new Point(left, top + 2));
        }
    }

    /// <summary>Each piece's words centred under it, cut to its width.</summary>
    void DrawLabels(DrawingContext dc, double width, double top, Brush brush, IReadOnlyList<long> joins)
    {
        var culture = Localization.Loc.Instance.Culture;
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var typeface = new Typeface("Noto Sans");
        var bounds = new List<double> { 0 };
        bounds.AddRange(joins.Select(X));
        bounds.Add(width);
        for (var i = 0; i < Labels!.Count && i + 1 < bounds.Count; i++)
        {
            var room = Math.Max(0, bounds[i + 1] - bounds[i] - 6);
            var formatted = new FormattedText(Labels[i], culture, FlowDirection.LeftToRight, typeface, 11, brush, dpi)
            {
                MaxTextWidth = Math.Max(1, room), MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis,
            };
            var left = bounds[i] + (bounds[i + 1] - bounds[i] - Math.Min(formatted.Width, room)) / 2;
            dc.DrawText(formatted, new Point(left, top + 2));
        }
    }

    int CutAt(double x)
    {
        if (Cuts is not { Count: > 0 } cuts) return -1;
        for (var i = 0; i < cuts.Count; i++)
            if (Math.Abs(x - X(cuts[i])) <= HandleGrab) return i;
        return -1;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        Focus();
        if (PointerPressed(e.GetPosition(this).X)) CaptureMouse();
        e.Handled = true;
    }

    /// <summary>The left button pressed at <paramref name="x"/> (device-independent pixels from the left): true when it holds an edge or a
    /// mark, which follows the pointer once it has moved <see cref="DragStart"/>; let go before that, it is a click that puts the playhead
    /// on the edge or mark. Public so the off-screen checks can drive the waveform as the mouse does.</summary>
    public bool PointerPressed(double x)
    {
        _cut = CutAt(x);
        _held = ShowRange && Math.Abs(x - X(RangeStart)) <= HandleGrab ? Drag.Start
            : ShowRange && Math.Abs(x - X(RangeEnd)) <= HandleGrab ? Drag.End
            : _cut >= 0 ? Drag.Cut
            : Drag.None;
        _drag = Drag.None;
        _pressX = x;
        if (_held == Drag.None) Position = Ms(x);
        return _held != Drag.None;
    }

    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseRightButtonUp(e);
        var index = CutAt(e.GetPosition(this).X);
        if (index < 0 || Cuts is not { } cuts) return;
        Cuts = cuts.Where((_, i) => i != index).ToList();
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var x = e.GetPosition(this).X;
        if (_held == Drag.None)
        {
            var near = ShowRange && (Math.Abs(x - X(RangeStart)) <= HandleGrab || Math.Abs(x - X(RangeEnd)) <= HandleGrab) || CutAt(x) >= 0;
            Cursor = near ? Cursors.SizeWE : Cursors.Hand;
            return;
        }
        PointerMoved(x);
    }

    /// <summary>The pointer at <paramref name="x"/> while the button is held: the edge or mark it holds follows it, from the moment it has
    /// moved <see cref="DragStart"/>.</summary>
    public void PointerMoved(double x)
    {
        if (_drag == Drag.None)
        {
            if (_held == Drag.None || Math.Abs(x - _pressX) < DragStart) return;
            _drag = _held;
        }
        var ms = Ms(x);
        var cuts = Cuts ?? [];
        var gap = Math.Max(0, MinRange);
        if (_drag == Drag.Start)
        {
            var limit = (cuts.Count > 0 ? cuts.Min() : RangeEnd) - gap;
            var low = MaxRange == long.MaxValue ? 0 : Math.Max(0, RangeEnd - MaxRange);
            RangeStart = Fit(ms, low, Math.Max(0, limit));
        }
        else if (_drag == Drag.End)
        {
            var limit = (cuts.Count > 0 ? cuts.Max() : RangeStart) + gap;
            var high = MaxRange == long.MaxValue ? Duration : Math.Min(Duration, RangeStart + MaxRange);
            RangeEnd = Fit(ms, Math.Min(Duration, limit), high);
        }
        else if (_drag == Drag.Cut && _cut < cuts.Count)
        {
            var sorted = cuts.ToList();
            var low = (_cut > 0 ? sorted[_cut - 1] : RangeStart) + gap;
            var high = (_cut < sorted.Count - 1 ? sorted[_cut + 1] : RangeEnd) - gap;
            if (high < low) return;
            sorted[_cut] = Math.Clamp(ms, low, high);
            Cuts = sorted;
        }
    }

    /// <summary>A value kept between two limits; when they cross (a mark against the limit) it stays as asked.</summary>
    static long Fit(long value, long low, long high) => low > high ? value : Math.Clamp(value, low, high);

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        PointerReleased();
        ReleaseMouseCapture();
    }

    /// <summary>The left button let go: a press on an edge or a mark that was not dragged puts the playhead on it (2026-12-22: a click by
    /// the trim's start took the edge, and the playhead could hardly be put there).</summary>
    public void PointerReleased()
    {
        var ended = _drag;
        if (ended == Drag.None && _held != Drag.None)
            Position = _held switch
            {
                Drag.Start => RangeStart,
                Drag.End => RangeEnd,
                _ => Cuts is { } cuts && _cut >= 0 && _cut < cuts.Count ? cuts[_cut] : Ms(_pressX),
            };
        _held = _drag = Drag.None;
        Commit(ended);
    }

    /// <summary>Alt+Tab or a dialog takes the mouse away: the drag ends there, and a press not dragged is no click.</summary>
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        var ended = _drag;
        _held = _drag = Drag.None;
        Commit(ended);
    }

    void Commit(Drag ended)
    {
        if (ended is not (Drag.Start or Drag.End) || RangeCommittedCommand is not { } command || !command.CanExecute(null)) return;
        command.Execute(null);
    }
}
