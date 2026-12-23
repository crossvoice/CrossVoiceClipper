using System.Windows;
using System.Windows.Controls.Primitives;

namespace CrossVoiceClipper.Desktop.Ui;

/// <summary>The vertical window (V3, 243): a uniform grid with as many columns as fit, each at least <see cref="MinItemWidth"/> wide, and
/// at most <see cref="MaxColumns"/> (Modelos' cards and components). It decides from the room it is given.</summary>
public sealed class FitGrid : UniformGrid
{
    public double MinItemWidth { get; set; } = 300;

    public int MaxColumns { get; set; } = 3;

    protected override Size MeasureOverride(Size constraint)
    {
        if (!double.IsInfinity(constraint.Width))
        {
            var columns = Math.Clamp((int)Math.Floor(constraint.Width / MinItemWidth), 1, MaxColumns);
            if (Columns != columns) Columns = columns;
        }
        return base.MeasureOverride(constraint);
    }
}
