using System.Windows;
using System.Windows.Controls;

namespace CrossVoiceClipper.Desktop.Ui;

/// <summary>The vertical window (V3, 243): a row of a text and its control, the control on the right while the text keeps
/// <see cref="TextLeast"/> beside it, and under the text otherwise. The control is what sits in the row's last column; the text is in
/// <see cref="TextColumn"/>. It decides from the room it is given, not from what its content asks for.</summary>
public sealed class ReflowRow : Grid
{
    readonly Dictionary<UIElement, (HorizontalAlignment Alignment, Thickness Margin, double MaxWidth)> _controls = [];
    GridLength? _controlWidth, _textWidth;
    bool _under, _applied;

    public int TextColumn { get; set; } = 1;

    public double TextLeast { get; set; } = 300;

    /// <summary>A set width to put the control under its text below; none: from <see cref="TextLeast"/> and the control's width.</summary>
    public double UnderBelow { get; set; } = double.NaN;

    /// <summary>The space between the text and the control under it.</summary>
    public double UnderGap { get; set; } = 10;

    public bool IsUnder => _under;

    protected override Size MeasureOverride(Size constraint)
    {
        if (!double.IsInfinity(constraint.Width) && ColumnDefinitions.Count > TextColumn + 1) Apply(constraint.Width);
        return base.MeasureOverride(constraint);
    }

    void Apply(double width)
    {
        var last = ColumnDefinitions.Count - 1;
        _controlWidth ??= ColumnDefinitions[last].Width;
        _textWidth ??= ColumnDefinitions[TextColumn].Width;
        if (_controls.Count == 0)
            foreach (UIElement child in Children)
                if (GetColumn(child) == last && child is FrameworkElement element) _controls[child] = (element.HorizontalAlignment, element.Margin, element.MaxWidth);
        if (_controls.Count == 0) return;
        // What sits before the text (an icon) and what the control asks for.
        var before = 0.0;
        for (var i = 0; i < TextColumn; i++) before += ColumnDefinitions[i].Width.IsAbsolute ? ColumnDefinitions[i].Width.Value : 0;
        var control = _controlWidth.Value.IsAbsolute ? _controlWidth.Value.Value : 0;
        if (!_controlWidth.Value.IsAbsolute)
            foreach (var child in _controls.Keys)
            {
                child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                control = Math.Max(control, child.DesiredSize.Width);
            }
        var under = double.IsNaN(UnderBelow) ? width < before + TextLeast + control : width < UnderBelow;
        if (under == _under && _applied) return;
        (_under, _applied) = (under, true);
        while (RowDefinitions.Count < 2) RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        ColumnDefinitions[last].Width = under ? new GridLength(0) : _controlWidth.Value;
        ColumnDefinitions[TextColumn].Width = under ? new GridLength(1, GridUnitType.Star) : _textWidth.Value;
        foreach (var (child, (alignment, margin, maxWidth)) in _controls)
        {
            SetRow(child, under ? 1 : 0);
            SetColumn(child, under ? TextColumn : last);
            if (child is not FrameworkElement element) continue;
            // A control of a set width keeps it at most and stretches to the text's width; another keeps its own width.
            element.HorizontalAlignment = !under ? alignment : _controlWidth.Value.IsAbsolute ? HorizontalAlignment.Stretch : HorizontalAlignment.Left;
            element.Margin = under ? new Thickness(0, UnderGap, 0, 0) : margin;
            element.MaxWidth = under && _controlWidth.Value.IsAbsolute ? Math.Min(maxWidth, _controlWidth.Value.Value) : maxWidth;
        }
    }
}
