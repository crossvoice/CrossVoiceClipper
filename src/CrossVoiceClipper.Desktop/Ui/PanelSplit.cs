using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.ViewModels;

namespace CrossVoiceClipper.Desktop.Ui;

/// <summary>The vertical window (V3, D285, 244 B and 246): a page's two panels, side by side while both keep their least
/// width, one above the other otherwise or as «Colocación» says. Its first two children are the panels in their usual order; its columns and
/// rows are its own; any further child is the second panel's alternative and goes where it goes. It decides from the room it is given, not
/// from what its content asks for.</summary>
public sealed class PanelSplit : Grid
{
    PanelLayout _layout = PanelLayout.Beside;
    bool _swapped;
    PanelArrangement? _arrangement;

    public PanelSplit()
    {
        Loaded += (_, _) => { if (_arrangement is not null) _arrangement.Changed += Rearrange; };
        Unloaded += (_, _) => { if (_arrangement is not null) _arrangement.Changed -= Rearrange; };
    }

    /// <summary>The page's «Colocación»; without one, only the room decides.</summary>
    public PanelArrangement? Arrangement
    {
        get => _arrangement;
        set
        {
            if (IsLoaded && _arrangement is not null) _arrangement.Changed -= Rearrange;
            _arrangement = value;
            if (IsLoaded && _arrangement is not null) _arrangement.Changed += Rearrange;
            InvalidateMeasure();
        }
    }

    /// <summary>The first panel's width side by side; none: it takes the rest.</summary>
    public double FirstWidth { get; set; } = double.NaN;

    /// <summary>The second panel's width side by side; none: it takes the rest.</summary>
    public double SecondWidth { get; set; } = double.NaN;

    /// <summary>What the panel that takes the rest needs side by side.</summary>
    public double RestLeast { get; set; } = 400;

    public double Gap { get; set; } = 16;

    /// <summary>How many children, from the first, are the first panel and its alternatives (the Compositor's proposals and editor).</summary>
    public int FirstCount { get; set; } = 1;

    /// <summary>One above the other, which panel takes the rest of the height: 0 none (each as tall as it is), 1 the first, 2 the second,
    /// 3 both, half each.</summary>
    public int StackedFill { get; set; }

    /// <summary>One above the other, the most the panel that does not fill may take (a list kept short).</summary>
    public double StackedMost { get; set; } = double.PositiveInfinity;

    public PanelLayout Layout => _layout;

    /// <summary>Raised when the panels move, for what depends on it (a margin, a list's shape).</summary>
    public event Action<PanelLayout>? LayoutChanged;

    void Rearrange() => InvalidateMeasure();

    protected override Size MeasureOverride(Size constraint)
    {
        if (Children.Count > FirstCount && !double.IsInfinity(constraint.Width)) Place(constraint.Width, constraint.Height);
        return base.MeasureOverride(constraint);
    }

    void Place(double width, double height)
    {
        var fixedWidth = (double.IsNaN(FirstWidth) ? 0 : FirstWidth) + (double.IsNaN(SecondWidth) ? 0 : SecondWidth);
        // With the second panel hidden (no file open), the first one has the whole page.
        var alone = !Seconds().Any(c => c.Visibility != Visibility.Collapsed);
        var fits = width >= fixedWidth + Gap + RestLeast || alone;
        var layout = _arrangement?.LayoutFor(width, double.IsInfinity(height) ? double.MaxValue : height, fits)
                     ?? (fits ? PanelLayout.Beside : PanelLayout.Stacked);
        var swapped = _arrangement?.SecondFirst == true;
        UIElement first = Children[0], second = Children[FirstCount];
        var (one, two) = swapped ? (second, first) : (first, second);
        var (oneWidth, twoWidth) = swapped ? (SecondWidth, FirstWidth) : (FirstWidth, SecondWidth);
        var star = new GridLength(1, GridUnitType.Star);
        Ensure(3);
        if (alone)
        {
            // The first panel has the whole page.
            Set(ColumnDefinitions[0], star);
            Set(ColumnDefinitions[1], new GridLength(0));
            Set(ColumnDefinitions[2], new GridLength(0));
            Set(RowDefinitions[0], star);
            Set(RowDefinitions[1], new GridLength(0));
            Set(RowDefinitions[2], new GridLength(0));
            RowDefinitions[0].MaxHeight = RowDefinitions[2].MaxHeight = double.PositiveInfinity;
            foreach (var child in Firsts()) Cell(child, 0, 0);
            foreach (var child in Seconds()) Cell(child, 0, 2);
        }
        else if (layout == PanelLayout.Beside)
        {
            Set(ColumnDefinitions[0], double.IsNaN(oneWidth) ? star : new GridLength(oneWidth));
            Set(ColumnDefinitions[1], new GridLength(Gap));
            Set(ColumnDefinitions[2], double.IsNaN(twoWidth) ? star : new GridLength(twoWidth));
            Set(RowDefinitions[0], star);
            Set(RowDefinitions[1], new GridLength(0));
            Set(RowDefinitions[2], new GridLength(0));
            RowDefinitions[0].MaxHeight = RowDefinitions[2].MaxHeight = double.PositiveInfinity;
            foreach (var child in Firsts()) Cell(child, 0, swapped ? 2 : 0);
            foreach (var child in Seconds()) Cell(child, 0, swapped ? 0 : 2);
        }
        else
        {
            Set(ColumnDefinitions[0], star);
            Set(ColumnDefinitions[1], new GridLength(0));
            Set(ColumnDefinitions[2], new GridLength(0));
            var fill = StackedFill is 0 or 3 ? null : StackedFill == 1 ? first : second;
            Set(RowDefinitions[0], one == fill || StackedFill == 3 ? star : GridLength.Auto);
            Set(RowDefinitions[1], new GridLength(Gap));
            Set(RowDefinitions[2], two == fill || StackedFill == 3 ? star : GridLength.Auto);
            RowDefinitions[0].MaxHeight = fill is not null && one != fill ? StackedMost : double.PositiveInfinity;
            RowDefinitions[2].MaxHeight = fill is not null && two != fill ? StackedMost : double.PositiveInfinity;
            foreach (var child in Firsts()) Cell(child, swapped ? 2 : 0, 0);
            foreach (var child in Seconds()) Cell(child, swapped ? 0 : 2, 0);
        }
        // One above the other, a page that holds the panels in a scroll viewer scrolls down; side by side, they fill its height.
        if (Parent is ScrollViewer scroll)
        {
            var bar = layout == PanelLayout.Beside ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
            if (scroll.VerticalScrollBarVisibility != bar) scroll.VerticalScrollBarVisibility = bar;
        }
        if (layout != _layout || swapped != _swapped)
        {
            (_layout, _swapped) = (layout, swapped);
            LayoutChanged?.Invoke(layout);
        }
    }

    IEnumerable<UIElement> Firsts() => Children.Cast<UIElement>().Take(FirstCount);

    IEnumerable<UIElement> Seconds() => Children.Cast<UIElement>().Skip(FirstCount);

    void Ensure(int count)
    {
        while (ColumnDefinitions.Count < count) ColumnDefinitions.Add(new ColumnDefinition());
        while (RowDefinitions.Count < count) RowDefinitions.Add(new RowDefinition());
    }

    static void Set(ColumnDefinition column, GridLength width) { if (column.Width != width) column.Width = width; }

    static void Set(RowDefinition row, GridLength height) { if (row.Height != height) row.Height = height; }

    static void Cell(UIElement element, int row, int column)
    {
        if (GetRow(element) != row) SetRow(element, row);
        if (GetColumn(element) != column) SetColumn(element, column);
    }
}

/// <summary>«Colocación»'s menu (244 B), for the project's tabs and for a global page's own button.</summary>
public static class ArrangeMenu
{
    public static void Show(Button button, PanelArrangement arrangement, Action? changed = null)
    {
        var menu = button.ContextMenu ??= new ContextMenu();
        menu.Items.Clear();
        menu.Items.Add(new MenuItem { Header = Loc.Text("Arrange.Title"), IsEnabled = false });
        foreach (var place in new[] { PanelPlace.Window, PanelPlace.Beside, PanelPlace.Stacked })
        {
            var item = new MenuItem { Header = PanelArrangement.PlaceText(place), IsCheckable = true, IsChecked = arrangement.Place == place };
            AutomationProperties.SetAutomationId(item, "Arrange" + place);
            item.Click += (_, _) => { arrangement.Place = place; changed?.Invoke(); };
            menu.Items.Add(item);
        }
        menu.Items.Add(new Separator());
        foreach (var (key, second) in new[] { (arrangement.FirstKey, false), (arrangement.SecondKey, true) })
        {
            var item = new MenuItem { Header = Loc.Text(key), IsCheckable = true, IsChecked = arrangement.SecondFirst == second };
            AutomationProperties.SetAutomationId(item, second ? "ArrangeSecondFirst" : "ArrangeFirstFirst");
            item.Click += (_, _) => { arrangement.SecondFirst = second; changed?.Invoke(); };
            menu.Items.Add(item);
        }
        menu.PlacementTarget = button;
        menu.Placement = PlacementMode.Bottom;
        menu.IsOpen = true;
    }
}
