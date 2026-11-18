using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace CrossVoiceClipper.Desktop.Views;

public partial class CategoriesView : UserControl
{
    public CategoriesView() => InitializeComponent();

    /// <summary>The editor takes the height the chips leave, so a tall window shows it whole; a
    /// short one scrolls the page instead of squeezing the editor.</summary>
    void FitEditor(object sender, SizeChangedEventArgs e) =>
        EditorPanel.MinHeight = Math.Max(0, PageScroll.ActualHeight - TemplatePanel.ActualHeight - EditorPanel.Margin.Top);

    /// <summary>The chips and the suggestions scroll inside the page: at their top or bottom the
    /// wheel scrolls the page.</summary>
    void PassWheelAtEdge(object sender, MouseWheelEventArgs e)
    {
        if (sender is not ScrollViewer inner) return;
        var atEdge = inner.ScrollableHeight <= 0 || (e.Delta > 0 && inner.VerticalOffset <= 0) || (e.Delta < 0 && inner.VerticalOffset >= inner.ScrollableHeight);
        if (!atEdge) return;
        e.Handled = true;
        PageScroll.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent, Source = inner });
    }

    void ShowMenu(object sender, RoutedEventArgs e)
    {
        var menu = More.ContextMenu!;
        menu.DataContext = DataContext;
        menu.PlacementTarget = More;
        menu.Placement = PlacementMode.Custom;
        // Right-aligned under the «⋯» button, as the project menu.
        menu.CustomPopupPlacementCallback = (popup, target, _) =>
            [new CustomPopupPlacement(new Point(target.Width - popup.Width, target.Height + 6), PopupPrimaryAxis.Horizontal)];
        menu.IsOpen = true;
    }
}
