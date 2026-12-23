using System.Windows;
using System.Windows.Controls;

namespace CrossVoiceClipper.Desktop.Ui;

/// <summary>The vertical window (V3, 243 and 246): a table's row that keeps its first and last columns and, when the table does not fit,
/// puts the columns between them in a second line under the first one, one after the other. A heading row
/// (<see cref="HideFolded"/>) hides those columns' titles instead. It decides from the room it is given.</summary>
public sealed class FoldingRow : Grid
{
    readonly List<(UIElement Child, int Column, Thickness Margin)> _middle = [];
    GridLength[]? _widths;
    WrapPanel? _line;
    bool _folded, _applied;
    HashSet<int>? _keep;
    readonly List<FrameworkElement> _centred = [];

    static readonly DependencyPropertyKey IsFoldedKey = DependencyProperty.RegisterReadOnly(nameof(IsFolded), typeof(bool), typeof(FoldingRow),
        new PropertyMetadata(false));

    /// <summary>Whether the row is folded now, for what shows only then (a row's figures in words).</summary>
    public static readonly DependencyProperty IsFoldedProperty = IsFoldedKey.DependencyProperty;

    /// <summary>Fold under this width; none: the sum of the set widths and <see cref="StarLeast"/>.</summary>
    public double FoldBelow { get; set; } = double.NaN;

    /// <summary>What the columns without a set width need, for the width to fold under.</summary>
    public double StarLeast { get; set; } = 160;

    /// <summary>A heading row hides the folded columns' titles.</summary>
    public bool HideFolded { get; set; }

    /// <summary>The space after each cell in the second line.</summary>
    public double LineGap { get; set; } = 14;

    /// <summary>The column that takes the first line's room when folded; the ones before it (an icon) stay as they are.</summary>
    public int MainColumn { get; set; }

    /// <summary>How many columns on the right stay on the first line (the actions).</summary>
    public int KeepRight { get; set; } = 1;

    public bool IsFolded => (bool)GetValue(IsFoldedProperty);

    /// <summary>Columns between the first and the kept right ones that stay on the first line all the same (a state), as «5» or «4,5».</summary>
    public string KeepColumns { get; set; } = "";

    protected override Size MeasureOverride(Size constraint)
    {
        if (!double.IsInfinity(constraint.Width) && ColumnDefinitions.Count >= 3) Apply(constraint.Width);
        return base.MeasureOverride(constraint);
    }

    void Apply(double width)
    {
        _widths ??= ColumnDefinitions.Select(c => c.Width).ToArray();
        var last = _widths.Length - KeepRight;
        var below = double.IsNaN(FoldBelow)
            ? _widths.Sum(w => w.IsAbsolute ? w.Value : 0) + _widths.Count(w => w.IsStar) * StarLeast
            : FoldBelow;
        var fold = width < below;
        if (fold == _folded && _applied) return;
        (_folded, _applied) = (fold, true);
        SetValue(IsFoldedKey, fold);
        _keep ??= KeepColumns.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(int.Parse).ToHashSet();
        if (_middle.Count == 0)
            foreach (UIElement child in Children)
                if (GetColumn(child) is var column && column > MainColumn && column < last && !_keep.Contains(column))
                    _middle.Add((child, column, child is FrameworkElement f ? f.Margin : default));
        _middle.Sort((a, b) => a.Column.CompareTo(b.Column));
        for (var i = 0; i < _widths.Length; i++)
            ColumnDefinitions[i].Width = !fold || _keep.Contains(i) || i < MainColumn ? _widths[i] : i == MainColumn ? new GridLength(1, GridUnitType.Star) : i < last ? new GridLength(0) : _widths[i];
        if (HideFolded)
        {
            foreach (var (child, _, _) in _middle) child.Visibility = fold ? Visibility.Collapsed : Visibility.Visible;
            return;
        }
        // A single cell to fold (Extracción's stages) takes the whole second line itself, as wide as the first column.
        if (_middle.Count == 1)
        {
            var (only, column, margin) = _middle[0];
            while (RowDefinitions.Count < 2) RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            SetRow(only, fold ? 1 : 0);
            SetColumn(only, fold ? MainColumn : column);
            if (only is FrameworkElement single) single.Margin = fold ? new Thickness(0, 6, 0, margin.Bottom) : margin;
            foreach (UIElement child in Children)
                if (child != only && (GetColumn(child) >= last || _keep.Contains(GetColumn(child)))) SetRowSpan(child, fold ? 2 : 1);
            return;
        }
        if (fold)
        {
            if (_line is null)
            {
                _line = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
                SetRow(_line, 1);
                SetColumn(_line, MainColumn);
                Children.Add(_line);
            }
            while (RowDefinitions.Count < 2) RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            foreach (var (child, _, margin) in _middle)
            {
                Children.Remove(child);
                if (child is FrameworkElement f) f.Margin = new Thickness(0, margin.Top, LineGap, margin.Bottom);
                _line.Children.Add(child);
            }
            _line.Visibility = Visibility.Visible;
            // The kept columns on the right span both lines.
            foreach (UIElement child in Children)
                if (child != _line && (GetColumn(child) >= last || _keep.Contains(GetColumn(child))))
                {
                    SetRowSpan(child, 2);
                    // Across both lines, a kept cell sits in their middle rather than stretching.
                    if (child is FrameworkElement { VerticalAlignment: VerticalAlignment.Stretch } f) { f.VerticalAlignment = VerticalAlignment.Center; _centred.Add(f); }
                }
        }
        else if (_line is not null)
        {
            foreach (var (child, column, margin) in _middle)
            {
                _line.Children.Remove(child);
                if (child is FrameworkElement f) f.Margin = margin;
                SetColumn(child, column);
                Children.Add(child);
            }
            _line.Visibility = Visibility.Collapsed;
            foreach (UIElement child in Children)
                if (child != _line && (GetColumn(child) >= last || _keep.Contains(GetColumn(child)))) SetRowSpan(child, 1);
            foreach (var f in _centred) f.VerticalAlignment = VerticalAlignment.Stretch;
            _centred.Clear();
        }
    }
}
