using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using CrossVoiceClipper.Desktop.ViewModels;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>The «Exportación» tab (81 B). Its view model does the work; this places its two panels (the vertical window, 245 B): side by
/// side while both fit; otherwise one column in the order things are chosen, with what will be generated and the buttons moved up under the
/// character and the destination, and the Overlay page below them; each panel as tall as what it holds. «Colocación» can choose either, and
/// which goes first.</summary>
public partial class ExportView : UserControl
{
    /// <summary>The choices' column; the gap; what the preview needs beside it: the page, its 300 of what will be generated, the panel.</summary>
    const double ChoicesWidth = 400, Gap = 16, PreviewNeed = 720, SummaryWidth = 300;
    /// <summary>From this width, in one column, the profiles go two by two and the character sits beside the destination.</summary>
    const double TwoByTwo = 640;

    Size _room;
    PanelLayout _layout = PanelLayout.Beside;
    bool? _profilesTwoByTwo;

    public ExportView()
    {
        InitializeComponent();
        Loaded += (_, _) => { PanelArrangement.Export.Changed += LayoutPanels; LayoutPanels(); };
        Unloaded += (_, _) => PanelArrangement.Export.Changed -= LayoutPanels;
    }

    /// <summary>What the page shows now, for the checks.</summary>
    public PanelLayout Layout => _layout;

    /// <summary>The room the page is given decides, not the size its panels ask for.</summary>
    protected override Size MeasureOverride(Size constraint)
    {
        if (!double.IsInfinity(constraint.Width) && !double.IsInfinity(constraint.Height) && constraint != _room)
        {
            _room = constraint;
            LayoutPanels();
        }
        return base.MeasureOverride(constraint);
    }

    void LayoutPanels()
    {
        var (width, height) = (_room.Width, _room.Height);
        if (width <= 0 || height <= 0) return;
        var arrangement = PanelArrangement.Export;
        _layout = arrangement.LayoutFor(width, height, width >= ChoicesWidth + Gap + PreviewNeed);
        var swap = arrangement.SecondFirst;
        var columns = ExportSplit.ColumnDefinitions;
        var rows = ExportSplit.RowDefinitions;
        var star = new GridLength(1, GridUnitType.Star);
        var auto = GridLength.Auto;
        var none = new GridLength(0);
        UIElement first = swap ? PreviewPanel : ChoicesPanel, second = swap ? ChoicesPanel : PreviewPanel;
        var beside = _layout == PanelLayout.Beside;
        if (beside)
        {
            columns[0].Width = swap ? star : new GridLength(ChoicesWidth);
            columns[1].Width = new GridLength(Gap);
            columns[2].Width = swap ? new GridLength(ChoicesWidth) : star;
            rows[0].Height = star; rows[1].Height = none; rows[2].Height = none;
            Place(first, 0, 0); Place(second, 0, 2);
        }
        else
        {
            columns[0].Width = star; columns[1].Width = none; columns[2].Width = none;
            // The choices as tall as they are; the preview has the rest and scrolls inside it.
            rows[0].Height = swap ? star : auto;
            rows[1].Height = new GridLength(Gap);
            rows[2].Height = swap ? auto : star;
            Place(first, 0, 0); Place(second, 2, 0);
        }
        // Nothing stretched: one above the other, each panel is as tall as what it holds.
        ChoicesPanel.VerticalAlignment = beside ? VerticalAlignment.Stretch : VerticalAlignment.Top;
        PreviewPanel.VerticalAlignment = beside ? VerticalAlignment.Stretch : VerticalAlignment.Top;
        ChoicesBody.RowDefinitions[1].Height = beside ? star : auto;

        // What will be generated and the buttons: in the preview beside, under the choices in one column.
        Move(SummaryBlock, beside ? PreviewGrid : ChoicesBody, beside ? 0 : 3, beside ? 1 : 0);
        PreviewGrid.ColumnDefinitions[1].Width = beside ? new GridLength(SummaryWidth) : none;
        SummaryBlock.Margin = new Thickness(0, beside ? 0 : 16, 0, 0);
        Move(ActionsBlock, beside ? PreviewBody : ChoicesBody, beside ? 2 : 4, 0);

        // In one column wide enough: the profiles two by two, the character beside the destination.
        var wide = !beside && width >= TwoByTwo;
        var fields = ChoiceFields.ColumnDefinitions;
        fields[1].Width = wide ? new GridLength(Gap) : none;
        fields[2].Width = wide ? new GridLength(1.4, GridUnitType.Star) : none;
        Place(DestinationField, wide ? 0 : 1, wide ? 2 : 0);
        if (_profilesTwoByTwo != wide)
        {
            _profilesTwoByTwo = wide;
            ProfileCards.ItemsPanel = wide ? TwoColumns() : new ItemsPanelTemplate(new FrameworkElementFactory(typeof(StackPanel)));
        }
    }

    static ItemsPanelTemplate TwoColumns()
    {
        var grid = new FrameworkElementFactory(typeof(UniformGrid));
        grid.SetValue(UniformGrid.ColumnsProperty, 2);
        return new ItemsPanelTemplate(grid);
    }

    static void Move(FrameworkElement element, Panel to, int row, int column)
    {
        if (element.Parent != to)
        {
            (element.Parent as Panel)?.Children.Remove(element);
            to.Children.Add(element);
        }
        Place(element, row, column);
    }

    static void Place(UIElement element, int row, int column)
    {
        Grid.SetRow(element, row);
        Grid.SetColumn(element, column);
    }
}
