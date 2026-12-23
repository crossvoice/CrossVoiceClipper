using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>The «Biblioteca» tab (62 A, 71 A). Its view model does the work; this keeps the chosen clip in sight when
/// it is chosen from outside the list (a filter, a refresh, playing another clip) or the list is ordered again (227 A), remembers where the divider
/// between the table and the editor was left (D113), and places the two (the vertical window, 240 A with B): side by side while both fit, one above
/// the other in a page taller than wide, or the list and the clip one at a time, as «Colocación» says.</summary>
public partial class LibraryView : UserControl
{
    const string EditorWidthKey = "libraryEditorWidth", TableHeightKey = "libraryTableHeight";
    /// <summary>The table's five columns (606) with the header's margins, the panel's padding and border; the editor's smallest width; the divider.</summary>
    /// <summary>The table's five columns with its margins, which the Library needs beside the editor to sit side by side; dragged narrower
    /// (D113), the table keeps 480 and shows each clip's state under its words.</summary>
    const double TableNeed = 724, TableMin = 480, EditorMin = 460, Gap = 16;

    double _editorWidth = 600;
    double? _tableHeight;
    PanelLayout _layout = PanelLayout.Beside;
    bool _clipOpen;

    public LibraryView()
    {
        InitializeComponent();
        if (DesktopPreferences.ReadNumber(EditorWidthKey) is { } width && width >= EditorMin && width < 4000) _editorWidth = width;
        if (DesktopPreferences.ReadNumber(TableHeightKey) is { } height && height >= 120 && height < 8000) _tableHeight = height;
        Loaded += (_, _) => { PanelArrangement.Library.Changed += LayoutPanels; LayoutPanels(); };
        Unloaded += (_, _) => PanelArrangement.Library.Changed -= LayoutPanels;
    }

    LibraryViewModel? Model => DataContext as LibraryViewModel;

    /// <summary>What the page shows now, for the checks.</summary>
    public PanelLayout Layout => _layout;
    public bool IsClipOpen => _clipOpen;

    void SplitResized(object sender, SizeChangedEventArgs e) { }

    Size _room;

    /// <summary>The room the page is given decides, not the size its two panels ask for: the table and the editor ask for more than a
    /// narrow page has, and the grid would keep that size and be cut.</summary>
    protected override Size MeasureOverride(Size constraint)
    {
        if (!double.IsInfinity(constraint.Width) && !double.IsInfinity(constraint.Height) && constraint != _room)
        {
            _room = constraint;
            LayoutPanels();
        }
        return base.MeasureOverride(constraint);
    }

    /// <summary>Under this width the filters' lists go under the search (240 A).</summary>
    const double FiltersInOneRow = 1000;

    void FiltersResized(object sender, SizeChangedEventArgs e)
    {
        var two = Filters.ActualWidth < FiltersInOneRow;
        if (two == (Grid.GetRow(Filters.Children[1]) == 1)) return;
        Filters.ColumnDefinitions[0].Width = two ? new GridLength(0) : new GridLength(2, GridUnitType.Star);
        Grid.SetColumnSpan(SearchBox, two ? 5 : 1);
        SearchBox.Margin = new Thickness(0, 0, 0, two ? 8 : 0);
        for (var i = 1; i < Filters.Children.Count; i++) Grid.SetRow(Filters.Children[i], two ? 1 : 0);
        // The lists' own gap is 10 on their left; the first one starts at the edge on its own row.
        if (Filters.Children[1] is FrameworkElement firstList) firstList.Margin = new Thickness(two ? 0 : 10, 0, 0, 0);
    }

    void LayoutPanels()
    {
        var width = _room.Width;
        var height = _room.Height;
        if (width <= 0 || height <= 0) return;
        var arrangement = PanelArrangement.Library;
        _layout = arrangement.LayoutFor(width, height, width >= TableNeed + Gap + EditorMin, canTakeTurns: true);
        var swap = arrangement.SecondFirst;
        var columns = Split.ColumnDefinitions;
        var rows = Split.RowDefinitions;
        foreach (var definition in columns) definition.MinWidth = 0;
        foreach (var definition in rows) definition.MinHeight = 0;
        var star = new GridLength(1, GridUnitType.Star);
        var none = new GridLength(0);
        UIElement first = swap ? EditorSide : TablePanel, second = swap ? TablePanel : EditorSide;
        switch (_layout)
        {
            case PanelLayout.Beside:
            {
                var editor = Math.Clamp(_editorWidth, EditorMin, Math.Max(EditorMin, width - Gap - TableMin));
                columns[0].Width = swap ? new GridLength(editor) : star;
                columns[1].Width = new GridLength(Gap);
                columns[2].Width = swap ? star : new GridLength(editor);
                columns[swap ? 2 : 0].MinWidth = TableMin;
                rows[0].Height = star; rows[1].Height = none; rows[2].Height = none;
                Place(first, 0, 0); Place(Divider, 0, 1); Place(second, 0, 2);
                break;
            }
            case PanelLayout.Stacked:
            {
                // The table keeps the height it was left at, else a little more than half; the editor has the rest, at least 320.
                var table = Math.Clamp(_tableHeight ?? height * 0.55, 160, Math.Max(160, height - Gap - 320));
                columns[0].Width = star; columns[1].Width = none; columns[2].Width = none;
                rows[0].Height = swap ? star : new GridLength(table);
                rows[1].Height = new GridLength(Gap);
                rows[2].Height = swap ? new GridLength(table) : star;
                Place(first, 0, 0); Place(Divider, 1, 0); Place(second, 2, 0);
                break;
            }
            default:
                columns[0].Width = star; columns[1].Width = none; columns[2].Width = none;
                rows[0].Height = star; rows[1].Height = none; rows[2].Height = none;
                Place(TablePanel, 0, 0); Place(EditorSide, 0, 0);
                break;
        }
        // 240 B: a table narrower than its five columns puts each clip's state under its words.
        var tableWidth = _layout == PanelLayout.Beside ? Math.Max(TableMin, width - Gap - Math.Clamp(_editorWidth, EditorMin, Math.Max(EditorMin, width - Gap - TableMin))) : width;
        Ui.NarrowTable.SetOn(TablePanel, tableWidth < TableNeed);
        var turns = _layout == PanelLayout.OneAtATime;
        if (!turns) _clipOpen = false;
        TablePanel.Visibility = turns && _clipOpen ? Visibility.Collapsed : Visibility.Visible;
        EditorSide.Visibility = turns && !_clipOpen ? Visibility.Collapsed : Visibility.Visible;
        Divider.Visibility = turns ? Visibility.Collapsed : Visibility.Visible;
        DeckBar.Visibility = turns && _clipOpen ? Visibility.Visible : Visibility.Collapsed;
        ShapeDivider(_layout == PanelLayout.Stacked);
        ShowWhere();
    }

    static void Place(UIElement element, int row, int column)
    {
        Grid.SetRow(element, row);
        Grid.SetColumn(element, column);
    }

    /// <summary>The divider is dragged sideways beside, up and down one above the other.</summary>
    void ShapeDivider(bool rows)
    {
        Divider.ResizeDirection = rows ? GridResizeDirection.Rows : GridResizeDirection.Columns;
        Divider.Cursor = rows ? Cursors.SizeNS : Cursors.SizeWE;
        Divider.Width = rows ? double.NaN : Gap;
        Divider.Height = rows ? Gap : double.NaN;
        var tip = Loc.Text(rows ? "Clips.Divider.Rows" : "Clips.Divider");
        Divider.ToolTip = tip;
        AutomationProperties.SetName(Divider, tip);
        Divider.ApplyTemplate();
        if (Divider.Template.FindName("Line", Divider) is Border line)
        {
            line.Width = rows ? double.NaN : 2;
            line.Height = rows ? 2 : double.NaN;
            line.HorizontalAlignment = rows ? HorizontalAlignment.Stretch : HorizontalAlignment.Center;
            line.VerticalAlignment = rows ? VerticalAlignment.Center : VerticalAlignment.Stretch;
            line.Margin = rows ? new Thickness(8, 0, 8, 0) : new Thickness(0, 8, 0, 8);
        }
    }

    void ShowChosen(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ListBox list && list.SelectedItem is { } chosen) list.ScrollIntoView(chosen);
        // A filter that leaves no clip chosen takes the page back to the list.
        if (_clipOpen && Model?.Selected is null) { _clipOpen = false; LayoutPanels(); }
        ShowWhere();
    }

    /// <summary>227 A: after a header orders the table, the chosen clip is brought into sight in its new place.</summary>
    void Reordered(object sender, RoutedEventArgs e) =>
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, () =>
        {
            if (ClipList.SelectedItem is { } chosen) ClipList.ScrollIntoView(chosen);
        });

    /// <summary>D254: another clip opens at its top, wherever the last one was left on the way to its decision.</summary>
    void ShowAnotherClip(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is ScrollViewer editor && (e.OldValue as ClipDetail)?.Id != (e.NewValue as ClipDetail)?.Id) editor.ScrollToTop();
    }

    /// <summary>D254: the decision is inside the editor's scroll, so a failure that appears there is brought into view with its
    /// «Reintentar» and «Descartar los cambios».</summary>
    void ShowFailure(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is FrameworkElement failure && e.NewValue is true)
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, (Action)failure.BringIntoView);
    }

    void SplitMoved(object sender, DragCompletedEventArgs e)
    {
        var swap = PanelArrangement.Library.SecondFirst;
        if (_layout == PanelLayout.Beside)
        {
            _editorWidth = Math.Round(Split.ColumnDefinitions[swap ? 0 : 2].ActualWidth);
            DesktopPreferences.WriteNumber(EditorWidthKey, _editorWidth);
        }
        else if (_layout == PanelLayout.Stacked)
        {
            _tableHeight = Math.Round(Split.RowDefinitions[swap ? 2 : 0].ActualHeight);
            DesktopPreferences.WriteNumber(TableHeightKey, _tableHeight.Value);
        }
    }

    // ------------------------------------------------------------------ 240 B: the list and the clip one at a time

    /// <summary>A click on a row, not on its ▶, opens the clip in the whole page.</summary>
    void OpenClip(object sender, MouseButtonEventArgs e)
    {
        if (_layout != PanelLayout.OneAtATime || e.OriginalSource is not DependencyObject source) return;
        for (var node = source; node is not null && node != ClipList; node = VisualTreeHelper.GetParent(node))
        {
            if (node is ButtonBase) return;
            if (node is ListBoxItem) { OpenChosen(); return; }
        }
    }

    void OpenClipByKey(object sender, KeyEventArgs e)
    {
        if (_layout != PanelLayout.OneAtATime || e.Key != Key.Enter || Model?.Selected is null) return;
        OpenChosen();
        e.Handled = true;
    }

    /// <summary>Opens the chosen clip, as a click on its row would (also for the checks).</summary>
    public void OpenChosen()
    {
        if (Model?.Selected is null) return;
        _clipOpen = true;
        LayoutPanels();
    }

    void DeckBack(object sender, RoutedEventArgs e)
    {
        _clipOpen = false;
        LayoutPanels();
        if (ClipList.SelectedItem is { } chosen) Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, () => ClipList.ScrollIntoView(chosen));
    }

    void DeckPrevious(object sender, RoutedEventArgs e) => Step(-1);

    void DeckNext(object sender, RoutedEventArgs e) => Step(1);

    void Step(int by)
    {
        if (Model is not { Selected: { } chosen } model) return;
        var at = model.Rows.IndexOf(chosen) + by;
        if (at >= 0 && at < model.Rows.Count) model.Selected = model.Rows[at];
    }

    void ShowWhere()
    {
        if (Model is not { } model || DeckBar.Visibility != Visibility.Visible) return;
        var at = model.Selected is { } chosen ? model.Rows.IndexOf(chosen) + 1 : 0;
        DeckWhere.Text = Loc.Format("Clips.Deck.Where", ("n", at.ToString("N0", Loc.Instance.Culture)), ("count", model.Rows.Count.ToString("N0", Loc.Instance.Culture)));
    }
}
